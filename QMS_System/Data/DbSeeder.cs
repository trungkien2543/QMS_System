using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QMS_System.Constants;
using QMS_System.Models;

namespace QMS_System.Data
{
    public static class DbSeeder
    {
        private const string DefaultUnitCode = "tt-hcm";
        private const string AdminRoleName = "Admin";
        private const string AdminUserName = "admin";

        public static async Task SeedDefaultUnitAsync(MyDBContext context)
        {
            if (await context.Units.AnyAsync(u => u.Code == DefaultUnitCode))
                return;

            context.Units.Add(new Unit
            {
                Code = DefaultUnitCode,
                Name = "Trung tâm Hành chính công TP.HCM",
                Email = "tt-hcm@example.com",   // Email và Phone đều có index unique
                Phone = "0280000001",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await context.SaveChangesAsync();
        }

        public static async Task SeedAdminAsync(MyDBContext context)
        {
            // Toàn bộ mã quyền đang khai báo trong Permissions
            var allPermissions = Permissions.All.Select(p => p.Code).ToList();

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
                // Role Admin chưa đủ quyền (vd vừa thêm module mới): bổ sung tại chỗ
                role.ListPermission = allPermissions;
            }

            await context.SaveChangesAsync();

            if (await context.Accounts.AnyAsync(a => a.UserName == AdminUserName))
                return;

            var admin = new Account
            {
                UserName = AdminUserName,
                FullName = "System Administrator",
                Email = "admin@example.com", // TODO: đổi sang email thật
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