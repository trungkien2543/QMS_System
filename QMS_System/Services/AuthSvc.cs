using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Auth;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace QMS_System.Services
{
    public class AuthSvc : IAuthSvc
    {
        private readonly MyDBContext _context;
        private readonly IMailSvc _mailSvc;
        private readonly JwtSettings _jwtSettings;
        private readonly PasswordHasher<Account> _passwordHasher = new();

        public AuthSvc(MyDBContext context, IMailSvc mailSvc, IOptions<JwtSettings> jwtOptions)
        {
            _context = context;
            _mailSvc = mailSvc;
            _jwtSettings = jwtOptions.Value;
        }

        // ================= Đăng nhập =================

        public async Task<LoginResult> LoginAsync(Login model)
        {
            var userName = model.UserName.Trim();

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.UserName == userName);

            if (account is null)
                throw new UnauthorizedException("Tên đăng nhập không đúng");

            var verify = _passwordHasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                model.Password
            );

            if (verify == PasswordVerificationResult.Failed)
                throw new UnauthorizedException("Mật khẩu không đúng");

            // Kiểm tra trạng thái sau khi đã đúng mật khẩu
            if (account.Status == AccountStatus.Inactive)
                throw new ForbiddenException("Tài khoản đã ngừng hoạt động");

            if (account.Status == AccountStatus.Locked)
                throw new ForbiddenException("Tài khoản đã bị khóa");

            // Thuật toán hash cũ hơn bản hiện tại thì hash lại
            if (verify == PasswordVerificationResult.SuccessRehashNeeded)
                account.PasswordHash = _passwordHasher.HashPassword(account, model.Password);

            // Ghi lại lần đăng nhập gần nhất
            account.LastLoginAt = DateTimeOffset.UtcNow;
            await _context.SaveChangesSafeAsync();

            var expiresAt = DateTimeOffset.UtcNow.AddMinutes(_jwtSettings.ExpireMinutes);

            return new LoginResult
            {
                AccessToken = GenerateToken(account, expiresAt)
            };
        }

        // ================= Quên mật khẩu =================

        // Bước 1: gửi mail chứa link đổi mật khẩu
        public async Task ForgotPasswordAsync(ForgotPassword model)
        {
            var userName = model.UserName.Trim();

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.UserName == userName)
                ?? throw new NotFoundException("Không tìm thấy tài khoản");

            if (string.IsNullOrWhiteSpace(account.Email))
                throw new BadRequestException("Tài khoản chưa có email để nhận link đổi mật khẩu");

            var token = JwtHelper.CreateResetToken(
                _jwtSettings, ResetAudience, account.Id, account.PasswordHash);
            var link = $"{_jwtSettings.ResetPasswordUrl}?token={Uri.EscapeDataString(token)}";

            // Gửi mail thất bại không làm hỏng việc
            _mailSvc.SendPasswordResetLink(account, link);
        }

        // Bước 2: người dùng mở link, nhập mật khẩu mới
        public async Task ConfirmForgotPasswordAsync(ConfirmForgotPassword model)
        {
            var principal = ValidateResetToken(model.Token);

            var idText = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!int.TryParse(idText, out var accountId))
                throw new BadRequestException("Link đổi mật khẩu không hợp lệ hoặc đã hết hạn");

            var account = await _context.Accounts.FindAsync(accountId)
                ?? throw new BadRequestException("Link đổi mật khẩu không hợp lệ hoặc đã hết hạn");

            // Mật khẩu đã đổi rồi thì dấu vân tay không còn khớp -> link chỉ dùng được 1 lần
            if (principal.FindFirstValue("fp") != JwtHelper.GetFingerprint(account.PasswordHash))
                throw new BadRequestException("Link đổi mật khẩu đã được sử dụng hoặc hết hiệu lực");

            account.PasswordHash = _passwordHasher.HashPassword(account, model.NewPassword);

            await _context.SaveChangesSafeAsync();
        }

        // ================= Helper =================

        private string GenerateToken(Account account, DateTimeOffset expiresAt)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new(ClaimTypes.Name, account.UserName),
                new("unitCode", account.UnitCode),
                new("userType", "account")
            };

            return JwtHelper.CreateToken(
                _jwtSettings.Key, _jwtSettings.Issuer, _jwtSettings.Audience, claims, expiresAt);
        }

        // Audience riêng để token đổi mật khẩu không dùng được thay token đăng nhập
        private string ResetAudience => _jwtSettings.Audience + ".reset";

        private ClaimsPrincipal ValidateResetToken(string token)
            => JwtHelper.ValidateToken(token, _jwtSettings.Key, _jwtSettings.Issuer, ResetAudience)
                ?? throw new BadRequestException("Link đổi mật khẩu không hợp lệ hoặc đã hết hạn");
    }
}