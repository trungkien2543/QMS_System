namespace QMS_System.Helpers
{
    public static class TimeHelper
    {
        public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

        public static readonly TimeSpan Open = new(8, 0, 0);
        public static readonly TimeSpan Close = new(17, 0, 0);

        // Lấy thời gian hiện tại theo giờ Việt Nam
        public static DateTimeOffset Now()
        {
            return DateTimeOffset.UtcNow.ToOffset(Offset);
        }

        public static DateTimeOffset NowUtc()
        {
            return DateTimeOffset.UtcNow;
        }

        // Lấy 00:00 hôm nay theo giờ Việt Nam
        public static DateTimeOffset TodayStart()
        {
            var now = Now();
            return new DateTimeOffset(now.Date, Offset);
        }

        // Lấy 00:00 hôm nay dưới dạng UTC
        public static DateTimeOffset TodayStartUtc()
        {
            return TodayStart().ToUniversalTime();
        }

        // Thời gian còn lại đến 00:00 ngày mai
        public static TimeSpan TimeUntilNextMidnight()
        {
            return TodayStart().AddDays(1) - NowUtc();
        }

        // Kiểm tra giờ làm việc
        public static bool IsWithinWorkingHours(DateTimeOffset now)
        {
            var time = now.ToOffset(Offset).TimeOfDay;
            return time >= Open && time < Close;
        }

        // Hiển thị theo giờ Việt Nam
        public static string FormatTime(DateTimeOffset? value)
        {
            return value.HasValue
                ? value.Value.ToOffset(TimeHelper.Offset).ToString("dd/MM/yyyy HH:mm:ss")
                : "";
        }

        // Đổi một mốc thời gian bất kỳ về UTC (offset 0), Npgsql chỉ nhận timestamptz với offset 0
        public static DateTimeOffset ToUtc(this DateTimeOffset value)
        {
            return value.ToOffset(TimeSpan.Zero);
        }
    }
}