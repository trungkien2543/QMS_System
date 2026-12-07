using QMS_System.Models;
using QMS_System.ViewModels.Counter;

namespace QMS_System.ViewModels.Account
{
    public class AccountInfo
    {
        public int Id { get; set; }
        public string UserName { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string? Phone { get; set; }
        public string UnitCode { get; set; } = default!;
        public int RoleId { get; set; }
        public string? RoleName { get; set; }
        public List<CounterRef> Counters { get; set; } = new();
        public AccountStatus Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? LastLoginAt { get; set; }
    }
}