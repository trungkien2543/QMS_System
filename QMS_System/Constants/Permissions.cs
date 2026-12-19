using System.ComponentModel;
using System.Reflection;
using QMS_System.ViewModels.Role;

namespace QMS_System.Constants
{
    // Danh sách quyền cố định của hệ thống.
    // Thêm quyền: khai báo const + [Description] tên hiển thị. Thêm module: thêm nested class có [Description].
    // Quy ước mã: số trước dấu chấm = module, số sau = hành động. Luôn lưu dạng string ("1.10" khác "1.1").
    public static class Permissions
    {
        [Description("Vai trò")] // Module 1
        public static class RolePermission
        {
            [Description("Xem vai trò")] public const string View = "1.1";
            [Description("Thêm vai trò")] public const string Create = "1.2";
            [Description("Sửa vai trò")] public const string Update = "1.3";
            [Description("Xóa vai trò")] public const string Delete = "1.4";
        }

        [Description("Tài khoản")] // Module 2
        public static class AccountPermission
        {
            [Description("Xem tài khoản")] public const string View = "2.1";
            [Description("Thêm tài khoản")] public const string Create = "2.2";
            [Description("Sửa tài khoản")] public const string Update = "2.3";
            [Description("Xóa tài khoản")] public const string Delete = "2.4";
        }

        [Description("Đơn vị")] // Module 3
        public static class UnitPermission
        {
            [Description("Xem đơn vị")] public const string View = "3.1";
            [Description("Thêm đơn vị")] public const string Create = "3.2";
            [Description("Sửa đơn vị")] public const string Update = "3.3";
            [Description("Xóa đơn vị")] public const string Delete = "3.4";
        }

        [Description("Dịch vụ")] // Module 4
        public static class ServicePermission
        {
            [Description("Xem dịch vụ")] public const string View = "4.1";
            [Description("Thêm dịch vụ")] public const string Create = "4.2";
            [Description("Sửa dịch vụ")] public const string Update = "4.3";
            [Description("Xóa dịch vụ")] public const string Delete = "4.4";
        }

        [Description("Quầy")] // Module 5
        public static class CounterPermission
        {
            [Description("Xem quầy")] public const string View = "5.1";
            [Description("Thêm quầy")] public const string Create = "5.2";
            [Description("Sửa quầy")] public const string Update = "5.3";
            [Description("Xóa quầy")] public const string Delete = "5.4";
        }

        [Description("Thiết bị")] // Module 6
        public static class DevicePermission
        {
            [Description("Xem thiết bị")] public const string View = "6.1";
            [Description("Thêm thiết bị")] public const string Create = "6.2";
            [Description("Sửa thiết bị")] public const string Update = "6.3";
            [Description("Xóa thiết bị")] public const string Delete = "6.4";
        }

        [Description("Tin tức")] // Module 7
        public static class NewsPermission
        {
            [Description("Xem tin tức")] public const string View = "7.1";
            [Description("Thêm tin tức")] public const string Create = "7.2";
            [Description("Sửa tin tức")] public const string Update = "7.3";
            [Description("Xóa tin tức")] public const string Delete = "7.4";
        }

        [Description("Phiếu")] // Module 8
        public static class TicketPermission
        {
            [Description("Xem phiếu")] public const string View = "8.1";
            [Description("Cấp số thủ công")] public const string Create = "8.2";
            [Description("Xuất danh sách phiếu")] public const string Export = "8.3";
            [Description("Xử lý phiếu (gọi, gọi lại, hoàn thành, bỏ qua)")] public const string Handle = "8.4";
            [Description("Đặt số ưu tiên")] public const string SetPriority = "8.5";
        }

        [Description("Quy tắc cấp số")] // Module 9
        public static class TicketNumberingRulePermission
        {
            [Description("Xem quy tắc cấp số")] public const string View = "9.1";
            [Description("Thêm quy tắc cấp số")] public const string Create = "9.2";
            [Description("Sửa quy tắc cấp số")] public const string Update = "9.3";
            [Description("Xóa quy tắc cấp số")] public const string Delete = "9.4";
        }

        [Description("Mẫu đánh giá")] // Module 10
        public static class FeedbackTemplatePermission
        {
            [Description("Xem mẫu đánh giá")] public const string View = "10.1";
            [Description("Thêm mẫu đánh giá")] public const string Create = "10.2";
            [Description("Sửa mẫu đánh giá")] public const string Update = "10.3";
            [Description("Xóa mẫu đánh giá")] public const string Delete = "10.4";
        }

        [Description("Khách hàng")] // Module 11
        public static class CustomerPermission
        {
            [Description("Xem khách hàng")] public const string View = "11.1";
            [Description("Sửa khách hàng")] public const string Update = "11.2";
            [Description("Khóa/mở khóa khách hàng")] public const string Lock = "11.3";
        }

        [Description("Lịch hẹn")] // Module 12
        public static class BookingPermission
        {
            [Description("Xem lịch hẹn")] public const string View = "12.1";
            [Description("Hủy lịch hẹn")] public const string Cancel = "12.2";
        }

        [Description("Thông báo")] // Module 13
        public static class NotificationPermission
        {
            [Description("Xem thông báo")] public const string View = "13.1";
            [Description("Gửi thông báo")] public const string Create = "13.2";
            [Description("Thử lại gửi thông báo")] public const string Retry = "13.3";
        }

        [Description("Đánh giá phiếu")] // Module 14
        public static class TicketFeedbackPermission
        {
            [Description("Xem đánh giá")] public const string View = "14.1";
            [Description("Thêm đánh giá")] public const string Create = "14.2";
            [Description("Sửa đánh giá")] public const string Update = "14.3";
            [Description("Xóa đánh giá")] public const string Delete = "14.4";
            [Description("Xuất đánh giá")] public const string Export = "14.5";
        }

        [Description("Cài đặt đánh giá")] // Module 15
        public static class FeedbackSettingPermission
        {
            [Description("Xem cài đặt đánh giá")] public const string View = "15.1";
            [Description("Sửa cài đặt đánh giá")] public const string Update = "15.2";
        }

        [Description("Chuyển quầy")] // Module 16
        public static class TicketTransferPermission
        {
            [Description("Chuyển phiếu sang quầy khác")] public const string Transfer = "16.1";
            [Description("Xem yêu cầu chuyển đến")] public const string View = "16.2";
            [Description("Tiếp nhận / từ chối phiếu chuyển")] public const string Respond = "16.3";
        }

        [Description("Phiên làm việc")] // Module 17
        public static class CounterSessionPermission
        {
            [Description("Xem quầy được phân công")] public const string View = "17.1";
            [Description("Mở phiên làm việc")] public const string Open = "17.2";
            [Description("Bật/tắt nhận số")] public const string SetReceiving = "17.3";
        }



        // Tự gom các hằng số string trong nested class, lấy tên từ [Description]
        private static readonly PermissionItem[] _all = typeof(Permissions)
            .GetNestedTypes()
            .SelectMany(t => t
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => new PermissionItem
                {
                    Code = (string)f.GetRawConstantValue()!,
                    Name = f.GetCustomAttribute<DescriptionAttribute>()?.Description ?? f.Name,
                    Module = t.GetCustomAttribute<DescriptionAttribute>()?.Description ?? t.Name
                }))
            .ToArray();

        private static readonly HashSet<string> _codes = _all.Select(p => p.Code).ToHashSet();

        public static IReadOnlyList<PermissionItem> All => _all;

        public static bool IsValid(string code) => _codes.Contains(code);
    }
}