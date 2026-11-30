using QMS_System.Models;

namespace QMS_System.ViewModels.Counter
{
    public class CounterListResponse
    {
        public string Code { get; set; } = default!;

        public string UnitCode { get; set; } = default!;

        public string Name { get; set; } = default!;

        public string? Description { get; set; }

        public CounterStatus Status { get; set; }

        public CounterOperatingStatus OperatingStatus { get; set; }
    }
}
