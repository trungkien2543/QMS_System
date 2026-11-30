using QMS_System.Models;

namespace QMS_System.ViewModels.Account
{
    public class ProfileInfo
    {
        public int Id { get; set; }
        public string UserName { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string? Phone { get; set; }
        public string? AvatarUrl { get; set; }
        public string? RoleName { get; set; }
        public string? CounterCode { get; set; }
        public string? CounterName { get; set; }
    }
}
