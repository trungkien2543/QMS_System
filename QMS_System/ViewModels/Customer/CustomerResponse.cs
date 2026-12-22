using QMS_System.Models;

namespace QMS_System.ViewModels.Customer
{
    public class CustomerResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public string? CCCD { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? UnitCode { get; set; }
        public string? UnitName { get; set; }
        public CustomerStatus Status { get; set; }
        public DateTimeOffset? SignUpAt { get; set; }
    }
}
