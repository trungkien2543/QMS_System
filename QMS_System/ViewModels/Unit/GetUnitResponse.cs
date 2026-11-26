using QMS_System.Models;

namespace QMS_System.ViewModels.Unit
{
    public class GetUnitResponse
    {
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string? DisplayName { get; set; }
        public string? Slogan { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Website { get; set; }
        public UnitStatus Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}
