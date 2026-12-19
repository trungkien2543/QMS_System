using QMS_System.Exceptions;

namespace QMS_System.Helpers
{
    public static class TimeZoneHelper
    {
        // Múi giờ mặc định của đơn vị (hiện chưa có cấu hình riêng theo đơn vị)
        public const string DefaultTimeZoneId = "Asia/Ho_Chi_Minh";

        public static TimeZoneInfo Resolve(string? timeZoneId)
        {
            var id = string.IsNullOrWhiteSpace(timeZoneId) ? DefaultTimeZoneId : timeZoneId.Trim();

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                throw new BadRequestException("Múi giờ không hợp lệ");
            }
        }

        public static DateTimeOffset ToLocal(DateTimeOffset value, string timeZoneId)
            => TimeZoneInfo.ConvertTime(value, Resolve(timeZoneId));
    }
}
