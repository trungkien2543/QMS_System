using Microsoft.IdentityModel.Tokens;
using QMS_System.Models;
using QMS_System.ViewModels.Auth;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace QMS_System.Helpers
{
    public static class JwtHelper
    {
        public static string CreateToken(
            string key, string issuer, string audience,
            IEnumerable<Claim> claims, DateTimeOffset expiresAt)
        {
            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiresAt.UtcDateTime,
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // Token đổi mật khẩu: Id và fingerprint của mật khẩu hiện tại
        public static string CreateResetToken(JwtSettings settings, string audience, int id, string passwordHash)
        {
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, id.ToString()),
                new("fp", GetFingerprint(passwordHash))
            };

            return CreateToken(
                settings.Key, settings.Issuer, audience, claims,
                DateTimeOffset.UtcNow.AddMinutes(settings.ResetTokenMinutes));
        }

        // Mật khẩu đổi thì fingerprint đổi, nên link đổi mật khẩu chỉ dùng được 1 lần
        public static string GetFingerprint(string passwordHash)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash));
            return Convert.ToHexString(hash)[..16];
        }

        // Token sai, hết hạn hoặc sai audience thì trả null
        public static ClaimsPrincipal? ValidateToken(string token, string key, string issuer, string audience)
        {
            try
            {
                return new JwtSecurityTokenHandler { MapInboundClaims = false }.ValidateToken(
                    token,
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = issuer,
                        ValidateAudience = true,
                        ValidAudience = audience,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                        ClockSkew = TimeSpan.Zero
                    },
                    out _);
            }
            catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
            {
                return null;
            }
        }
    }
}