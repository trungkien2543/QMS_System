using QMS_System.Models;

namespace QMS_System.ViewModels.CounterSession
{
    public enum CounterAccessState
    {
        Vacant = 0,   // Chưa ai truy cập
        Opened = 1,   // Có người truy cập, đã mở quầy
        Closed = 2    // Có người truy cập, đang đóng quầy
    }

    public class MyCounterResponse
    {
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public CounterStatus Status { get; set; }
        public CounterOperatingStatus OperatingStatus { get; set; }

        public CounterAccessState AccessState { get; set; }

        // Account hiện tại đang có session mở tại quầy này
        public bool IsCurrentSession { get; set; }

        // Người đang truy cập quầy (null nếu chưa ai truy cập)
        public string? CurrentStaffName { get; set; }
    }
}
