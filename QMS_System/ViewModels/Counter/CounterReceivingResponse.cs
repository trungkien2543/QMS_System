using QMS_System.Models;

namespace QMS_System.ViewModels.Counter
{
    public class CounterReceivingResponse
    {
        public string CounterCode { get; set; } = default!;
        public string CounterName { get; set; } = default!;
        public CounterOperatingStatus OperatingStatus { get; set; }
        public bool IsReceiving { get; set; }
        public DateTimeOffset? PausedAt { get; set; }
    }
}
