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
using System.Text.RegularExpressions;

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
        private static readonly Regex _counterCodeRegex = new(@"^[A-Za-z0-9_-]{1,50}$", RegexOptions.Compiled);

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
            var counters = await ValidateCountersAsync(model.CounterCodes, model.UnitCode);

            var account = _mapper.Map<Account>(model);
            foreach (var counter in counters)
            {
                account.Counters.Add(counter);
            }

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
            // Counters bị mapper bỏ qua (Ignore), xử lý riêng bên dưới
            _mapper.Map(model, account);

            // null = không đổi quầy; danh sách rỗng = bỏ hết phân quầy; có phần tử = thay toàn bộ danh sách
            if (model.CounterCodes is not null)
            {
                await UpdateCountersAsync(account, model.CounterCodes);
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

        // Đọc lại tài khoản (kèm RoleName, danh sách quầy) sau khi tạo/cập nhật để trả về cho client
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

        // Kiểm tra danh sách quầy được phân: đúng định dạng, tồn tại, cùng đơn vị với tài khoản
        // và đang hoạt động. Mã trùng nhau được gộp lại. Trả về danh sách rỗng khi không phân quầy.
        private async Task<List<Counter>> ValidateCountersAsync(List<string>? counterCodes, string unitCode)
        {
            var codes = (counterCodes ?? new List<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct()
                .ToList();

            if (codes.Count == 0)
                return new List<Counter>();

            var invalid = codes.Where(c => !_counterCodeRegex.IsMatch(c)).ToList();
            if (invalid.Count > 0)
                throw new BadRequestException(
                    $"Mã quầy không hợp lệ (chỉ gồm chữ, số, gạch ngang, gạch dưới, tối đa 50 ký tự): {string.Join(", ", invalid)}");

            // Lấy entity có theo dõi để gán trực tiếp vào account.Counters
            var counters = await _context.Counters
                .Where(c => codes.Contains(c.Code))
                .ToListAsync();

            var missing = codes.Except(counters.Select(c => c.Code)).ToList();
            if (missing.Count > 0)
                throw new BadRequestException($"Quầy không tồn tại: {string.Join(", ", missing)}");

            var otherUnit = counters.Where(c => c.UnitCode != unitCode).Select(c => c.Code).ToList();
            if (otherUnit.Count > 0)
                throw new BadRequestException(
                    $"Quầy không thuộc đơn vị của tài khoản: {string.Join(", ", otherUnit)}");

            var inactive = counters.Where(c => c.Status != CounterStatus.Active).Select(c => c.Code).ToList();
            if (inactive.Count > 0)
                throw new BadRequestException($"Quầy đang ngưng hoạt động: {string.Join(", ", inactive)}");

            return counters;
        }

        // Thay toàn bộ danh sách quầy của tài khoản: chỉ gỡ quầy không còn trong danh sách mới,
        // chỉ thêm quầy chưa có
        private async Task UpdateCountersAsync(Account account, List<string> counterCodes)
        {
            await _context.Entry(account).Collection(a => a.Counters).LoadAsync();

            var newCounters = await ValidateCountersAsync(counterCodes, account.UnitCode);
            var newCodes = newCounters.Select(c => c.Code).ToHashSet();

            var removed = account.Counters.Where(c => !newCodes.Contains(c.Code)).ToList();

            // Đang có phiên mở ở quầy sắp bị gỡ thì không cho gỡ, tránh phiên và quầy được phân lệch nhau
            if (removed.Count > 0)
            {
                var openCounterCode = await _context.CounterSessions
                    .Where(s => s.AccountId == account.Id && s.EndedAt == null)
                    .Select(s => s.CounterCode)
                    .FirstOrDefaultAsync();

                if (openCounterCode != null && removed.Any(c => c.Code == openCounterCode))
                    throw new ConflictException(
                        $"Tài khoản đang có phiên làm việc tại quầy {openCounterCode}, hãy kết thúc phiên trước khi gỡ quầy này");
            }

            foreach (var counter in removed)
            {
                account.Counters.Remove(counter);
            }

            var currentCodes = account.Counters.Select(c => c.Code).ToHashSet();
            foreach (var counter in newCounters.Where(c => !currentCodes.Contains(c.Code)))
            {
                account.Counters.Add(counter);
            }
        }
    }
}