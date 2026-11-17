using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace QMS_System.Services
{
    public class CallSoundSvc
    {
        private readonly string _audioFolder;
        private const string VoiceSuffix = "-default";
        private readonly IMemoryCache _cache;

        public CallSoundSvc(IWebHostEnvironment env, IMemoryCache cache)
        {
            _audioFolder = Path.Combine(env.ContentRootPath, "QMS_Voice");
            _cache = cache;
        }

        /// <summary>"Mời số {ticketNumber} đến quầy {counterCode}" -> base64 của file WAV.</summary>
        public string BuildCallSound(string ticketNumber, string counterCode)
        {
            if (string.IsNullOrWhiteSpace(ticketNumber))
                throw new ArgumentException("Mã ticket không được để trống");
            if (string.IsNullOrWhiteSpace(counterCode))
                throw new ArgumentException("Mã quầy không được để trống");

            var key = $"callsound:{ticketNumber.Trim().ToUpperInvariant()}:{counterCode.Trim().ToUpperInvariant()}";
            if (_cache.TryGetValue(key, out string? cached) && cached != null)
                return cached;

            Console.WriteLine(_audioFolder);

            var clips = new List<string> { "welcome" };
            clips.AddRange(SplitToClips(ticketNumber));
            clips.Add("come-to");
            clips.AddRange(SplitToClips(counterCode));

            byte[]? fmt = null;
            using var data = new MemoryStream();

            foreach (var name in clips)
            {
                var path = Path.Combine(_audioFolder, name + ".wav");
                if (!File.Exists(path))
                    throw new FileNotFoundException($"Thiếu file âm thanh: {name}.wav");

                var (clipFmt, clipData) = ReadWav(File.ReadAllBytes(path));

                fmt ??= clipFmt;          // lấy fmt của file đầu tiên (welcome.wav, 48000 Hz)
                data.Write(clipData);     // không so sánh nữa
            }

            var fmt16 = fmt!.AsSpan(0, 16).ToArray();
            var result = Convert.ToBase64String(WriteWav(fmt16, data.ToArray()));
            _cache.Set(key, result, TimeSpan.FromHours(1));
            return result;
        }

        // Tách chuỗi thành tên clip: chỉ giữ chữ và số (a-z, 0-9), bỏ ký tự khác như "-", "_"
        private static IEnumerable<string> SplitToClips(string text)
        {
            foreach (var ch in text.Trim().ToUpperInvariant())
            {
                if ((ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9'))
                    yield return ch + VoiceSuffix;   // "A-default", "0-default"
            }
        }

        private static (byte[] fmt, byte[] data) ReadWav(byte[] bytes)
        {
            if (bytes.Length < 12
                || Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF"
                || Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE")
                throw new InvalidOperationException("Không phải file WAV hợp lệ");

            byte[]? fmt = null, data = null;
            int pos = 12;

            while (pos + 8 <= bytes.Length)
            {
                var id = Encoding.ASCII.GetString(bytes, pos, 4);
                int size = BitConverter.ToInt32(bytes, pos + 4);
                int start = pos + 8;
                int len = Math.Min(size, bytes.Length - start);

                if (id == "fmt ") fmt = bytes.AsSpan(start, len).ToArray();
                else if (id == "data") data = bytes.AsSpan(start, len).ToArray();

                pos = start + size + (size % 2);
            }

            if (fmt == null || data == null)
                throw new InvalidOperationException("File WAV thiếu chunk fmt hoặc data");

            return (fmt, data);
        }

        private static byte[] WriteWav(byte[] fmt, byte[] data)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);

            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(4 + (8 + fmt.Length) + (8 + data.Length));
            w.Write(Encoding.ASCII.GetBytes("WAVE"));

            w.Write(Encoding.ASCII.GetBytes("fmt "));
            w.Write(fmt.Length);
            w.Write(fmt);

            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(data.Length);
            w.Write(data);

            return ms.ToArray();
        }

        private static bool SameFormat(byte[] a, byte[] b)
    => a.Length >= 16 && b.Length >= 16
       && a.AsSpan(0, 16).SequenceEqual(b.AsSpan(0, 16));

        private static string Describe(byte[] fmt)
        {
            ushort tag = BitConverter.ToUInt16(fmt, 0);      // 1 = PCM
            ushort channels = BitConverter.ToUInt16(fmt, 2);
            int sampleRate = BitConverter.ToInt32(fmt, 4);
            ushort bits = BitConverter.ToUInt16(fmt, 14);
            return $"tag={tag}, kênh={channels}, {sampleRate}Hz, {bits}bit";
        }
    }
}