namespace QMS_System.Helpers
{
    public static class DateTimeOffsetExtensions
    {
        public static DateTimeOffset ToUtcOffset(this DateTimeOffset value)
            => value.ToOffset(TimeSpan.Zero);
    }
}
