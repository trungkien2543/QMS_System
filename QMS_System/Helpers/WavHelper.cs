using System.Text;

namespace QMS_System.Helpers
{
    public static class WavHelper
    {
        private const int FmtLength = 16;

        // Ghép nhiều file WAV thành 1 file; lấy định dạng (fmt) của file đầu tiên
        public static byte[] Concat(IEnumerable<string> filePaths)
        {
            byte[]? fmt = null;
            using var data = new MemoryStream();

            foreach (var path in filePaths)
            {
                var (clipFmt, clipData) = Read(File.ReadAllBytes(path));

                fmt ??= clipFmt.AsSpan(0, FmtLength).ToArray();
                data.Write(clipData);
            }

            if (fmt == null)
                throw new InvalidOperationException("Không có file WAV nào để ghép");

            return Write(fmt, data.ToArray());
        }

        private static (byte[] Fmt, byte[] Data) Read(byte[] bytes)
        {
            if (bytes.Length < 12
                || Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF"
                || Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE")
                throw new InvalidOperationException("Không phải file WAV hợp lệ");

            byte[]? fmt = null, data = null;
            var pos = 12;

            while (pos + 8 <= bytes.Length)
            {
                var id = Encoding.ASCII.GetString(bytes, pos, 4);
                var size = BitConverter.ToInt32(bytes, pos + 4);
                if (size < 0)
                    throw new InvalidOperationException("File WAV bị lỗi kích thước chunk");

                var start = pos + 8;
                var len = Math.Min(size, bytes.Length - start);

                if (id == "fmt ") fmt = bytes.AsSpan(start, len).ToArray();
                else if (id == "data") data = bytes.AsSpan(start, len).ToArray();

                pos = start + size + (size % 2);
            }

            if (fmt == null || data == null)
                throw new InvalidOperationException("File WAV thiếu chunk fmt hoặc data");

            if (fmt.Length < FmtLength)
                throw new InvalidOperationException("Chunk fmt của file WAV không hợp lệ");

            return (fmt, data);
        }

        private static byte[] Write(byte[] fmt, byte[] data)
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
    }
}
