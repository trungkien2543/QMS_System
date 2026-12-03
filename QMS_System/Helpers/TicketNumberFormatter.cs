using QMS_System.Exceptions;
using QMS_System.Models;

namespace QMS_System.Helpers
{
    public static class TicketNumberFormatter
    {
        public const int CodeLength = 3;
        public const int NumberLength = 5;
        public const int MaxNumber = 99999;

        // Lấy 3 ký tự đầu của mã dịch vụ hoặc mã nhập tay, viết hoa
        public static string ResolveCode(
            NumberingCodeSource source, string? manualCode, string? serviceCode)
        {
            var raw = source == NumberingCodeSource.Manual ? manualCode : serviceCode;

            if (string.IsNullOrWhiteSpace(raw) || raw.Trim().Length < CodeLength)
                throw new BadRequestException(
                    $"Mã dùng để cấp số phải có tối thiểu {CodeLength} ký tự");

            return raw.Trim()[..CodeLength].ToUpperInvariant();
        }

        public static string Format(string code, int number, NumberingCodePosition position)
        {
            if (number < 1 || number > MaxNumber)
            {
                throw new ConflictException("Đã cấp hết số trong ngày");
            }

            var digits = number.ToString().PadLeft(NumberLength, '0'); // Đệm thêm số 0 

            if (position == NumberingCodePosition.Prefix)
            {
                return $"{code}{digits}";
            }

            return $"{digits}{code}";
        }
    }
}
