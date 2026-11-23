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
            if (!int.TryParse(context.User.FindFirstValue("roleId"), out var roleId))
                return;

            var permissions = await _cache.GetOrCreateAsync(PermissionCache.Key(roleId), async entry =>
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
