using QMS_System.Exceptions;
using System.Text.RegularExpressions;

namespace QMS_System.Helpers
{
    public static class ContentSafetyHelper
    {
        private static readonly Regex UnsafePattern = new(
            @"<\s*/?\s*(script|iframe|object|embed|style|link|meta|form|svg)\b"
            + @"|<[^>]*\bon[a-z]+\s*="
            + @"|javascript\s*:|vbscript\s*:|data\s*:\s*text/html",
            RegexOptions.IgnoreCase | RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(200));

        private static readonly Regex ControlChars =
            new(@"[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F]", RegexOptions.Compiled);

        // Bỏ ký tự điều khiển, cắt khoảng trắng đầu cuối, chặn mã script/HTML nguy hiểm
        public static string Clean(string? value, string name, int maxLength, bool required = true)
        {
            var text = ControlChars.Replace(value ?? string.Empty, string.Empty).Trim();

            if (text.Length == 0)
            {
                if (required)
                    throw new BadRequestException($"{name} không được để trống");
                return string.Empty;
            }

            if (text.Length > maxLength)
                throw new BadRequestException($"{name} tối đa {maxLength} ký tự");

            var isUnsafe = false;
            try
            {
                isUnsafe = UnsafePattern.IsMatch(text);
            }
            catch (RegexMatchTimeoutException)
            {
                isUnsafe = true;
            }

            if (isUnsafe)
                throw new BadRequestException($"{name} chứa nội dung không an toàn");

            return text;
        }
    }
}
