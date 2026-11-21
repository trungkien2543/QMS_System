using QMS_System.Models;

namespace QMS_System.ViewModels.Account
{
    public class AccountProfile
    {
        public int Id { get; set; }
        public string UserName { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string? Phone { get; set; }
        public byte[]? Avatar { get; set; }
        public string? RoleName { get; set; }
    }
}
