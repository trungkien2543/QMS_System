
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QMS_System.Constants;
using QMS_System.Models;

namespace QMS_System.Data
{
    public static class DbSeeder
    {
        private const string DefaultUnitCode = "TT-HCM";
        private const string AdminRoleName = "Admin";
        private const string AdminUserName = "admin";

        public static async Task SeedDefaultUnitAsync(MyDBContext context)
        {
            var defaultUnits = new List<Unit>
            {
                new Unit
                {
                    Code = "TT-HCM",
                    Name = "Trung tâm Hành chính công TP.HCM",
                    Email = "tt-hcm@example.com",
                    Phone = "0280000001",
                    CreatedAt = DateTimeOffset.UtcNow
                },
                new Unit
                {
                    Code = "TT-HN",
                    Name = "Trung tâm Hành chính công TP. Hà Nội",
                    Email = "tt-hn@example.com",
                    Phone = "0240000001",
                    CreatedAt = DateTimeOffset.UtcNow
                }
            };

            // Lấy danh sách mã đơn vị hiện có.
            // Không phân biệt chữ hoa và chữ thường.
            var existingCodes = (await context.Units
                .Select(u => u.Code)
                .ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Chỉ thêm những đơn vị chưa tồn tại.
            var unitsToAdd = defaultUnits
                .Where(u => !existingCodes.Contains(u.Code))
                .ToList();

            if (unitsToAdd.Count == 0)
                return;

            await context.Units.AddRangeAsync(unitsToAdd);
            await context.SaveChangesAsync();
        }

        public static async Task SeedAdminAsync(MyDBContext context)
        {
            // Toàn bộ mã quyền đang khai báo trong Permissions.
            var allPermissions = Permissions.All
                .Select(p => p.Code)
                .ToList();

            var role = await context.Roles
                .FirstOrDefaultAsync(r => r.Name == AdminRoleName);

            if (role is null)
            {
                role = new Role
                {
                    Name = AdminRoleName,
                    Description = "Quản trị hệ thống",
                    ListPermission = allPermissions
                };

                context.Roles.Add(role);
            }
            else if (allPermissions.Except(role.ListPermission).Any())
            {
                // Bổ sung quyền mới nếu Permissions có thêm quyền.
                role.ListPermission = allPermissions;
            }

            await context.SaveChangesAsync();

            // Nếu tài khoản Admin đã tồn tại thì không tạo lại.
            if (await context.Accounts.AnyAsync(a => a.UserName == AdminUserName))
                return;

            // Kiểm tra đơn vị mặc định đã tồn tại chưa.
            var defaultUnitExists = await context.Units
                .AnyAsync(u => u.Code == DefaultUnitCode);

            if (!defaultUnitExists)
            {
                throw new InvalidOperationException(
                    $"Không tìm thấy đơn vị mặc định có mã {DefaultUnitCode}. " +
                    "Hãy chạy SeedDefaultUnitAsync trước SeedAdminAsync."
                );
            }

            var admin = new Account
            {
                UserName = AdminUserName,
                FullName = "System Administrator",
                Email = "admin@example.com",
                UnitCode = DefaultUnitCode,
                RoleId = role.Id,
                Status = AccountStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow
            };

            admin.PasswordHash = new PasswordHasher<Account>()
                .HashPassword(admin, "Admin@123");

            context.Accounts.Add(admin);
            await context.SaveChangesAsync();
        }
    }
}
