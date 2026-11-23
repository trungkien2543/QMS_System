using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using QMS_System.Authorization;
using QMS_System.Models;
using System.Security.Claims;

namespace QMS_System.Handlers
{
    public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
    {
        private readonly MyDBContext _context;
        private readonly IMemoryCache _cache;

        public PermissionHandler(MyDBContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermissionRequirement requirement)
        {
            if (!int.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
                return;

            // Role hiện tại của tài khoản (cache 5 phút, bị xóa khi đổi role)
            var roleId = await _cache.GetOrCreateAsync(PermissionCache.AccountRoleKey(accountId), async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);

                return await _context.Accounts
                    .AsNoTracking()
                    .Where(a => a.Id == accountId)
                    .Select(a => (int?)a.RoleId)
                    .FirstOrDefaultAsync();
            });

            if (roleId is null)
                return;

            // Quyền của role (phần này giữ nguyên như cũ)
            var permissions = await _cache.GetOrCreateAsync(PermissionCache.Key(roleId.Value), async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);

                return await _context.Roles
                    .AsNoTracking()
                    .Where(r => r.Id == roleId)
                    .Select(r => r.ListPermission)
                    .FirstOrDefaultAsync() ?? new List<string>();
            });

            if (permissions!.Contains(requirement.Permission))
                context.Succeed(requirement);
        }
    }
}
