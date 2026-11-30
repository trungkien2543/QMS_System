using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;

using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Account;
using QMS_System.Models;
using QMS_System.Exceptions;
using Microsoft.Extensions.Caching.Memory;
using QMS_System.Authorization;
using Npgsql;
using QMS_System.Helpers;

namespace QMS_System.Services
{
    public class AccountSvc : IAccountSvc
    {
        private readonly MyDBContext _context;
        private readonly IMapper _mapper;
        private readonly IMailSvc _mailSvc;
        private readonly PasswordHasher<Account> _passwordHasher = new();
        private readonly IMemoryCache _cache;

        private const int _maxAvatarBytes = 30 * 1024 * 1024; // 30 MB

        public AccountSvc(MyDBContext context, IMapper mapper, IMailSvc mailSvc, IMemoryCache cache)
        {
            _context = context;
            _mapper = mapper;
            _mailSvc = mailSvc;
            _cache = cache;
        }

        // ================= Tự phục vụ =================

        public async Task<ProfileInfo> GetProfileAsync(int accountId)
        {
            var profile = await _context.Accounts
                .AsNoTracking()
                .Where(a => a.Id == accountId)
                .ProjectTo<ProfileInfo>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy tài khoản");

            // Avatar là byte[] nên không map trong SQL được: đọc riêng rồi đổi sang base64
            byte[]? avatarStream = await _context.Accounts
                .AsNoTracking()
                .Where(a => a.Id == accountId)
                .Select(a => a.Avatar)
                .FirstOrDefaultAsync();

            if (avatarStream != null)
            {
                string base64 = Convert.ToBase64String(avatarStream);
                profile.AvatarUrl = $"data:image/jpeg;base64,{base64}";
            }

            return profile;
        }

        public async Task<ProfileInfo> UpdateProfileAsync(int accountId, ProfileUpdate model)
        {
            var account = await GetAccountAsync(accountId);

            _mapper.Map(model, account);

            // Có gửi ảnh mới thì đọc + kiểm tra rồi mới thay; không gửi thì giữ ảnh cũ
            if (model.Avatar is not null)
                account.Avatar = await ImageHelper.ReadImageAsync(model.Avatar, "Ảnh đại diện");

            await _context.SaveChangesSafeAsync();

            return await GetProfileAsync(accountId);
        }

        public async Task ChangePasswordAsync(int accountId, ChangePassword model)
        {
            var account = await GetAccountAsync(accountId);

            var result = _passwordHasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                model.OldPassword
            );

            if (result == PasswordVerificationResult.Failed)
                throw new BadRequestException("Mật khẩu cũ không đúng");

            account.PasswordHash = _passwordHasher.HashPassword(
                account,
                model.NewPassword
            );

            await _context.SaveChangesSafeAsync();
        }

        // ================= Quản trị =================

        public async Task<List<AccountInfo>> GetAllAsync()
        {
            return await _context.Accounts
                .AsNoTracking()
                .OrderBy(a => a.UserName)
                .ProjectTo<AccountInfo>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        public async Task<AccountInfo> CreateAsync(AccountCreate model)
        {
            await EnsureUnitAndRoleExistAsync(model.UnitCode, model.RoleId);

            // Quầy là tùy chọn: quản trị / bộ phận không ngồi quầy thì để trống
            string? counterCode = await ValidateCounterAsync(model.CounterCode, model.UnitCode);

            var account = _mapper.Map<Account>(model);
            account.CounterCode = counterCode;
            account.PasswordHash = _passwordHasher.HashPassword(
                account,
                model.Password
            );

            _context.Accounts.Add(account);
            await _context.SaveChangesSafeAsync();

            var info = await GetInfoAsync(account.Id);

            // Tài khoản đã tạo xong; gửi mail thất bại không làm hỏng việc tạo
            _mailSvc.SendAccountCreated(account, model.Password);

            return info;
        }

        public async Task<AccountInfo> UpdateAsync(int id, AccountUpdate model)
        {
            var account = await GetAccountAsync(id);

            // Chỉ kiểm tra các trường được gửi lên
            if (model.RoleId.HasValue
                && !await _context.Roles.AnyAsync(r => r.Id == model.RoleId.Value))
            {
                throw new BadRequestException("Vai trò không tồn tại");
            }

            // Không cho đổi đơn vị khi cập nhật (AccountUpdate không có UnitCode)
            // CounterCode bị mapper bỏ qua (Ignore), xử lý riêng bên dưới
            _mapper.Map(model, account);

            // null = không đổi quầy; chuỗi rỗng = bỏ phân quầy; có giá trị = đổi sang quầy đó
            if (model.CounterCode is not null)
            {
                string? newCounterCode = await ValidateCounterAsync(model.CounterCode, account.UnitCode);

                if (newCounterCode != account.CounterCode)
                {
                    // Đang có phiên mở thì không đổi quầy, tránh phiên và quầy được phân lệch nhau
                    bool hasOpenSession = await _context.CounterSessions
                        .AnyAsync(s => s.AccountId == id && s.EndedAt == null);

                    if (hasOpenSession)
                        throw new ConflictException("Tài khoản đang có phiên làm việc, hãy kết thúc phiên trước khi đổi quầy");

                    account.CounterCode = newCounterCode;
                }
            }

            await _context.SaveChangesSafeAsync();

            // Có thể đã đổi role -> bỏ cache để lần kiểm tra quyền sau đọc lại
            _cache.Remove(PermissionCache.AccountRoleKey(id));

            return await GetInfoAsync(id);
        }

        public async Task ResetPasswordAsync(int id, ResetPassword model)
        {
            var account = await GetAccountAsync(id);

            account.PasswordHash = _passwordHasher.HashPassword(
                account,
                model.NewPassword
            );

            await _context.SaveChangesSafeAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var account = await GetAccountAsync(id);

            _context.Accounts.Remove(account);
            await _context.SaveChangesSafeAsync();

            // Có thể đã đổi role -> bỏ cache để lần kiểm tra quyền sau đọc lại
            _cache.Remove(PermissionCache.AccountRoleKey(id));
        }

        // ================= Helper =================

        // Lấy tài khoản theo id, không có thì ném NotFoundException (404)
        private async Task<Account> GetAccountAsync(int id)
        {
            return await _context.Accounts.FindAsync(id)
                ?? throw new NotFoundException("Không tìm thấy tài khoản");
        }

        // Đọc lại tài khoản (kèm RoleName) sau khi tạo/cập nhật để trả về cho client
        private async Task<AccountInfo> GetInfoAsync(int id)
        {
            var info = await _context.Accounts
                .AsNoTracking()
                .Where(a => a.Id == id)
                .ProjectTo<AccountInfo>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();

            return info ?? throw new NotFoundException("Không tìm thấy tài khoản");
        }

        private async Task EnsureUnitAndRoleExistAsync(string unitCode, int roleId)
        {
            if (!await _context.Units.AnyAsync(u => u.Code == unitCode))
                throw new BadRequestException("Đơn vị không tồn tại");

            if (!await _context.Roles.AnyAsync(r => r.Id == roleId))
                throw new BadRequestException("Vai trò không tồn tại");
        }

        // Kiểm tra quầy được phân: phải tồn tại, cùng đơn vị với tài khoản và đang hoạt động.
        // Trả về null khi không phân quầy (null hoặc chuỗi rỗng)
        private async Task<string?> ValidateCounterAsync(string? counterCode, string unitCode)
        {
            if (string.IsNullOrWhiteSpace(counterCode))
                return null;

            var counter = await _context.Counters
                .AsNoTracking()
                .Where(c => c.Code == counterCode)
                .Select(c => new { c.UnitCode, c.Status })
                .FirstOrDefaultAsync()
                ?? throw new BadRequestException("Quầy không tồn tại");

            if (counter.UnitCode != unitCode)
                throw new BadRequestException("Quầy không thuộc đơn vị của tài khoản");

            if (counter.Status != CounterStatus.Active)
                throw new BadRequestException("Quầy đang ngưng hoạt động");

            return counterCode;
        }
    }
}