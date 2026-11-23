using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using QMS_System.Exceptions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Auth;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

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
            {
                account.PasswordHash = _passwordHasher.HashPassword(account, model.Password);
                await _context.SaveChangesAsync();
            }

            // Ghi lại lần đăng nhập gần nhất
            account.LastLoginAt = DateTimeOffset.UtcNow;
            await _context.SaveChangesAsync();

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

            var token = CreateResetToken(account);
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
            if (principal.FindFirstValue("fp") != GetPasswordFingerprint(account))
                throw new BadRequestException("Link đổi mật khẩu đã được sử dụng hoặc hết hiệu lực");

            account.PasswordHash = _passwordHasher.HashPassword(account, model.NewPassword);

            await _context.SaveChangesAsync();
        }

        // ================= Helper =================

        private string GenerateToken(Account account, DateTimeOffset expiresAt)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new(ClaimTypes.Name, account.UserName),
                new("unitCode", account.UnitCode)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                notBefore: DateTimeOffset.UtcNow.UtcDateTime,
                expires: expiresAt.UtcDateTime,
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // Audience riêng để token đổi mật khẩu không dùng được thay token đăng nhập
        private string ResetAudience => _jwtSettings.Audience + ".reset";

        private string CreateResetToken(Account account)
        {
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
                new("fp", GetPasswordFingerprint(account))
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: ResetAudience,
                claims: claims,
                expires: DateTimeOffset.UtcNow
                    .AddMinutes(_jwtSettings.ResetTokenMinutes)
                    .UtcDateTime,
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private ClaimsPrincipal ValidateResetToken(string token)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));

            try
            {
                return new JwtSecurityTokenHandler { MapInboundClaims = false }.ValidateToken(
                    token,
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = _jwtSettings.Issuer,
                        ValidateAudience = true,
                        ValidAudience = ResetAudience,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = key,
                        ClockSkew = TimeSpan.Zero
                    },
                    out _);
            }
            catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
            {
                throw new BadRequestException("Link đổi mật khẩu không hợp lệ hoặc đã hết hạn");
            }
        }

        // Tạo ra một fingerprint chỉ có giá trị sử dụng 1 lần cho duy nhất 1 lần đổi mật khẩu
        private static string GetPasswordFingerprint(Account account)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(account.PasswordHash));
            return Convert.ToHexString(hash)[..16];
        }
    }
}
