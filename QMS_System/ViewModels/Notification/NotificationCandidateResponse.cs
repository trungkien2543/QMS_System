using System.Text.Json.Serialization;

namespace QMS_System.ViewModels.Notification
{
    public class NotificationCandidateResponse
    {
        // Mã khách hàng
        public int CustomerId { get; set; }
        public string Name { get; set; } = default!;
        public string? Email { get; set; }
        public bool IsValid { get; set; }
        public string? InvalidReason { get; set; }

        [JsonIgnore]
        public bool AccountActive { get; set; }
    }
}
