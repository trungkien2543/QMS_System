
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

        private const string _uqAccountEmail = "IX_Accounts_Email";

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
                account.Avatar = await ReadAvatarAsync(model.Avatar);

            await _context.SaveChangesAsync();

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

            await _context.SaveChangesAsync();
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
            var userName = model.UserName.Trim();

            if (await _context.Accounts.AnyAsync(a => a.UserName == userName))
                throw new ConflictException("Tên đăng nhập đã tồn tại");

            await EnsureUnitAndRoleExistAsync(model.UnitCode, model.RoleId);

            var account = _mapper.Map<Account>(model);
            account.PasswordHash = _passwordHasher.HashPassword(
                account,
                model.Password
            );

            _context.Accounts.Add(account);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsEmailUniqueViolation(ex))
            {
                throw new ConflictException("Email đã tồn tại");
            }

            var info = await GetInfoAsync(account.Id);

            // Tài khoản đã tạo xong; gửi mail thất bại không làm hỏng việc tạo
            _mailSvc.SendAccountCreated(account, model.Password);

            return info;
        }

        public async Task<AccountInfo> UpdateAsync(int id, AccountUpdate model)
        {
            var account = await GetAccountAsync(id);

            // Chỉ kiểm tra các trường được gửi lên
            var userName = model.UserName?.Trim();

            if (!string.IsNullOrEmpty(userName)
                && await _context.Accounts.AnyAsync(
                    a => a.UserName == userName && a.Id != id))
            {
                throw new ConflictException("Tên đăng nhập đã tồn tại");
            }

            if (model.RoleId.HasValue
                && !await _context.Roles.AnyAsync(r => r.Id == model.RoleId.Value))
            {
                throw new BadRequestException("Vai trò không tồn tại");
            }

            // Không cho đổi đơn vị khi cập nhật (AccountUpdate không có UnitCode)
            _mapper.Map(model, account);

            await _context.SaveChangesAsync();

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

            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var account = await GetAccountAsync(id);

            _context.Accounts.Remove(account);
            await _context.SaveChangesAsync();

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

        // Yêu cầu ảnh: JPEG/JPG, PNG, WEBP; tỷ lệ 1:1; tối đa 30 MB
        private static void ValidateAvatar(byte[] avatar)
        {
            if (avatar.Length > _maxAvatarBytes)
                throw new BadRequestException("Ảnh đại diện tối đa 30 MB");

            try
            {
                // Đọc header theo nội dung thực của file,
                // không tin vào đuôi file / content-type
                var info = Image.Identify(avatar);

                if (info is null
                    || info.Metadata.DecodedImageFormat is not (
                        JpegFormat or PngFormat or WebpFormat))
                {
                    throw new BadRequestException(
                        "Ảnh đại diện chỉ hỗ trợ định dạng JPEG/JPG, PNG, WEBP"
                    );
                }
            }
            catch (Exception ex) when (
                ex is UnknownImageFormatException
                or InvalidImageContentException)
            {
                throw new BadRequestException("Ảnh không hợp lệ hoặc bị lỗi");
            }
        }

        private static async Task<byte[]> ReadAvatarAsync(IFormFile file)
        {
            if (file.Length == 0)
                throw new BadRequestException("Ảnh đại diện không hợp lệ hoặc bị lỗi");

            if (file.Length > _maxAvatarBytes)
                throw new BadRequestException("Ảnh đại diện tối đa 30 MB");

            using var stream = new MemoryStream((int)file.Length);
            stream.Position = 0;
            await file.CopyToAsync(stream);

            var bytes = stream.ToArray();
            ValidateAvatar(bytes);
            return bytes;
        }

        private static bool IsEmailUniqueViolation(DbUpdateException ex)
                => ex.InnerException is PostgresException pg
                && pg.SqlState == PostgresErrorCodes.UniqueViolation
                && pg.ConstraintName == _uqAccountEmail;
    }
}
