using QMS_System.Models;

namespace QMS_System.ViewModels.Service
{
    public class ServiceDetailResponse
    {
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public int AverageProcessingSeconds { get; set; }
        public CounterAssignmentMode CounterAssignmentMode { get; set; }
        public ServiceStatus Status { get; set; }
        public string UnitCode { get; set; } = default!;

        public List<ServiceCounterResponse> Counters { get; set; } = new();
        public PagedResponse<ServiceTicketResponse> Tickets { get; set; } = new();
    }
}
