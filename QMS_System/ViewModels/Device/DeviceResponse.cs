using QMS_System.Models;

namespace QMS_System.ViewModels.Device
{
    public class DeviceResponse
    {
        public string Code { get; set; } = default!;

        public string UnitCode { get; set; } = default!;

        public string Name { get; set; } = default!;

        public DeviceType Type { get; set; }

        public DeviceStatus Status { get; set; }

        public string? IpAddress { get; set; }

        public int Volume { get; set; }

        // Chỉ dành cho màn hình trung tâm và màn hình quầy
        public bool? ShowQueue { get; set; }

        public DeviceConnectionStatus ConnectionStatus { get; set; }

        public DateTimeOffset? LastHeartbeatAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public List<CodeNameResponse> Services { get; set; } = new();

        public List<CodeNameResponse> Counters { get; set; } = new();
    }
}
