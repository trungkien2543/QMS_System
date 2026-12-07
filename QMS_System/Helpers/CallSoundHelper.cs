using QMS_System.Exceptions;

namespace QMS_System.Helpers
{
    public static class CallSoundHelper
    {
        private const string VoiceSuffix = "-default";

        // Khóa cache chuẩn hóa, nơi gọi dùng chung để không bị lệch hoa/thường
        public static string CacheKey(string ticketNumber, string counterCode)
            => $"callsound:{ticketNumber.Trim().ToUpperInvariant()}:{counterCode.Trim().ToUpperInvariant()}";

        // "Mời số {ticketNumber} đến quầy {counterCode}" -> base64 của file WAV
        public static string BuildBase64(string audioFolder, string ticketNumber, string counterCode)
        {
            if (string.IsNullOrWhiteSpace(ticketNumber))
                throw new BadRequestException("Mã ticket không được để trống");

            if (string.IsNullOrWhiteSpace(counterCode))
                throw new BadRequestException("Mã quầy không được để trống");

            var clips = new List<string> { "welcome" };
            clips.AddRange(SplitToClips(ticketNumber));
            clips.Add("come-to");
            clips.AddRange(SplitToClips(counterCode));

            var paths = clips.Select(name => ResolvePath(audioFolder, name)).ToList();

            return Convert.ToBase64String(WavHelper.Concat(paths));
        }

        // Chỉ giữ chữ và số (A-Z, 0-9), bỏ ký tự khác như "-", "_"
        private static IEnumerable<string> SplitToClips(string text)
        {
            foreach (var ch in text.Trim().ToUpperInvariant())
            {
                if ((ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9'))
                    yield return ch + VoiceSuffix;   // "A-default", "0-default"
            }
        }

        private static string ResolvePath(string audioFolder, string clipName)
        {
            var path = Path.Combine(audioFolder, clipName + ".wav");

            // Thiếu file là lỗi cấu hình server nên để rơi vào 500 (handler ẩn message gốc, vẫn log)
            if (!File.Exists(path))
                throw new FileNotFoundException($"Thiếu file âm thanh: {clipName}.wav");

            return path;
        }
    }
}
