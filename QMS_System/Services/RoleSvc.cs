using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using QMS_System.Authorization;
using QMS_System.Constants;
using QMS_System.Exceptions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Role;

namespace QMS_System.Services
{
    public class RoleSvc : IRoleSvc
    {
        private readonly MyDBContext _db;
        private readonly IMapper _mapper;
        private const string _uqRoleName = "IX_Roles_Name";
        private readonly IMemoryCache _cache;


        public RoleSvc(MyDBContext db, IMapper mapper, IMemoryCache cache)
        {
            _db = db;
            _mapper = mapper;
            _cache = cache;
        }

        public async Task<List<RoleListItem>> GetAllAsync()
        {
            return await _db.Roles
                .AsNoTracking()
                .OrderBy(r => r.Name)
                .ProjectTo<RoleListItem>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        public async Task<RoleDetail> GetByIdAsync(int id)
        {
            var role = await _db.Roles
                .AsNoTracking()
                .ProjectTo<RoleDetail>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(r => r.Id == id);

            return role ?? throw new NotFoundException("Không tìm thấy vai trò");
        }

        public async Task<RoleDetail> CreateAsync(RoleUpsert model)
        {
            ValidatePermissions(model.ListPermission);

            var role = _mapper.Map<Role>(model);
            _db.Roles.Add(role);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsNameUniqueViolation(ex))
            {
                throw new ConflictException("Tên vai trò đã tồn tại");
            }

            return _mapper.Map<RoleDetail>(role);
        }

        public async Task<RoleDetail> UpdateAsync(int id, RoleUpsert model)
        {
            var role = await _db.Roles.FindAsync(id)
                ?? throw new NotFoundException("Không tìm thấy vai trò");

            ValidatePermissions(model.ListPermission);
            _mapper.Map(model, role);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsNameUniqueViolation(ex))
            {
                throw new ConflictException("Tên vai trò đã tồn tại");
            }

            // Quyền của vai trò đã đổi -> bỏ cache để lần kiểm tra quyền sau đọc lại từ DB
            _cache.Remove(PermissionCache.Key(id));

            // Đọc lại để trả đủ cả danh sách account đang dùng role
            return await GetByIdAsync(id);
        }

        public async Task DeleteAsync(int id)
        {
            var item = await _db.Roles
                               .Where(r => r.Id == id)
                               .Select(r => new { Role = r, AccountCount = r.Accounts.Count })
                               .FirstOrDefaultAsync()
                               ?? throw new NotFoundException("Không tìm thấy vai trò");

            if (item.AccountCount > 0)
                throw new ConflictException(
                    $"Không thể xóa: còn {item.AccountCount} tài khoản đang dùng vai trò này");

            _db.Roles.Remove(item.Role);
            await _db.SaveChangesAsync();

            // Quyền của vai trò đã đổi -> bỏ cache để lần kiểm tra quyền sau đọc lại từ DB
            _cache.Remove(PermissionCache.Key(id));

        }
        private static void ValidatePermissions(IEnumerable<string> permissions)
        {
            var invalid = permissions.Where(p => !Permissions.IsValid(p)).Distinct().ToList();
            if (invalid.Count > 0)
                throw new BadRequestException($"Quyền không hợp lệ: {string.Join(", ", invalid)}");
        }

        private static bool IsNameUniqueViolation(DbUpdateException ex)
                                                => ex.InnerException is PostgresException pg
                                                && pg.SqlState == PostgresErrorCodes.UniqueViolation
                                                && pg.ConstraintName == _uqRoleName;

    }
}
