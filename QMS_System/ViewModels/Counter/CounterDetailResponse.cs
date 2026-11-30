using QMS_System.Models;

namespace QMS_System.ViewModels.Counter
{
    public class CounterDetailResponse
    {
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public string UnitCode { get; set; } = default!;
        public CounterStatus Status { get; set; }
        public CounterOperatingStatus OperatingStatus { get; set; }

        public List<CounterServiceResponse> Services { get; set; } = new();
        public List<CounterAccountResponse> Accounts { get; set; } = new();
    }

    public class CounterServiceResponse
    {
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
    }

    public class CounterAccountResponse
    {
        public int Id { get; set; }
        public string UserName { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string? Phone { get; set; }
    }

    public class CounterTicketResponse
    {
        public long HandlingId { get; set; }
        public long TicketId { get; set; }
        public string TicketNumber { get; set; } = default!;
        public string ServiceCode { get; set; } = default!;
        public string ServiceName { get; set; } = default!;
        public DateTimeOffset? StartedAt { get; set; }
        public DateTimeOffset? EndedAt { get; set; }
    }
}
