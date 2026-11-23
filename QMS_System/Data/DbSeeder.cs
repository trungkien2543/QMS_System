using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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
            if (await context.Accounts.AnyAsync(a => a.UserName == "admin"))
                return;

            var role = await context.Roles
                .FirstOrDefaultAsync(r => r.Name == "Admin");

            if (role is null)
            {
                role = new Role
                {
                    Name = "Admin",
                    Description = "Quản trị hệ thống"
                };

                context.Roles.Add(role);
                await context.SaveChangesAsync();
            }

            var admin = new Account
            {
                UserName = "admin",
                FullName = "System Administrator",
                UnitCode = "GLOBAL",
                RoleId = role.Id
            };

            admin.PasswordHash = new PasswordHasher<Account>()
                .HashPassword(admin, "Admin@123");

            context.Accounts.Add(admin);
            await context.SaveChangesAsync();
        }
    }
}
