using QMS_System.Models;

namespace QMS_System.ViewModels.Service
{
    public class ServiceCounterResponse
    {
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public CounterStatus Status { get; set; }
    }
}
