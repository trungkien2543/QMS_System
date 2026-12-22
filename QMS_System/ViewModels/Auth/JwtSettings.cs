namespace QMS_System.ViewModels.Auth
{
    public class JwtSettings
    {
        public string Key { get; set; } = default!;
        public string Issuer { get; set; } = default!;
        public string Audience { get; set; } = default!;
        public int ExpireMinutes { get; set; } = 480;
        public int ResetTokenMinutes { get; set; } = 15;
        public string ResetPasswordUrl { get; set; } = default!;

        public string CustomerResetPasswordUrl { get; set; } = default!;
    }
}
