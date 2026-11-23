using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QMS_System.Constants;
using QMS_System.Models;

namespace QMS_System.Data
{
    public static class DbSeeder
    {
        public static async Task SeedGlobalUnitAsync(MyDBContext context)
        {
            var exists = await context.Units
                .AnyAsync(u => u.Code == "GLOBAL");

            if (exists)
                return;

            var globalUnit = new Unit
            {
                Code = "GLOBAL",
                Name = "Đơn vị toàn hệ thống",
                DisplayName = "Toàn hệ thống",
                Status = UnitStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow
            };

            context.Units.Add(globalUnit);
            await context.SaveChangesAsync();
        }

        public static async Task SeedAdminAsync(MyDBContext context)
        {
            // Toàn bộ mã quyền đang khai báo trong Permissions
            var allPermissions = Permissions.All.Select(p => p.Code).ToList();

            var role = await context.Roles
                .FirstOrDefaultAsync(r => r.Name == "Admin");

            if (role is null)
            {
                role = new Role
                {
                    Name = "Admin",
                    Description = "Quản trị hệ thống",
                    ListPermission = allPermissions
                };

                context.Roles.Add(role);
            }
            else if (!role.ListPermission.OrderBy(p => p).SequenceEqual(allPermissions.OrderBy(p => p)))
            {
                // Role Admin đã có từ trước (hoặc vừa thêm quyền mới vào Permissions):
                // đồng bộ lại để admin luôn có đủ quyền
                role.ListPermission = allPermissions;
            }

            await context.SaveChangesAsync();

            if (await context.Accounts.AnyAsync(a => a.UserName == "admin"))
                return;

            var admin = new Account
            {
                UserName = "admin",
                FullName = "System Administrator",
                Email = "admin@example.com", // TODO: đổi sang email thật
                UnitCode = "GLOBAL",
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
