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