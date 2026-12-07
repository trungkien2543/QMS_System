namespace QMS_System.Helpers
{
    public static class WorkingTime
    {
        public static readonly TimeSpan VnOffset = TimeSpan.FromHours(7);
        public static readonly TimeSpan Open = new(8, 0, 0);
        public static readonly TimeSpan Close = new(17, 0, 0);

        // Mở từ 08:00 (gồm) đến 17:00 (không gồm), theo giờ Việt Nam
        public static bool IsWithinWorkingHours(DateTimeOffset now)
        {
            var time = now.ToOffset(VnOffset).TimeOfDay;
            return time >= Open && time < Close;
        }

        // Mốc 00:00 hôm nay theo giờ Việt Nam, trả về dạng UTC để dùng trong truy vấn DB
        public static DateTimeOffset GetTodayStart(DateTimeOffset now)
        {
            var vn = now.ToOffset(VnOffset);
            return new DateTimeOffset(vn.Year, vn.Month, vn.Day, 0, 0, 0, VnOffset).ToUtcOffset();
        }
    }
}
