namespace QMS_System.Helpers
{
    public static class VietnamTimeHelper
    {
        public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

        public static readonly TimeSpan Open = new(8, 0, 0);
        public static readonly TimeSpan Close = new(17, 0, 0);

        // Lấy thời gian hiện tại theo giờ Việt Nam
        public static DateTimeOffset Now()
        {
            return DateTimeOffset.UtcNow.ToOffset(Offset);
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
            return TodayStart().AddDays(1) - DateTimeOffset.UtcNow;
        }

        // Kiểm tra giờ làm việc
        public static bool IsWithinWorkingHours(DateTimeOffset now)
        {
            var time = now.ToOffset(Offset).TimeOfDay;
            return time >= Open && time < Close;
        }
    }
}