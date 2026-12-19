namespace QMS_System.ViewModels.Notification
{
    public class NotificationInvalidRecipientResponse
    {
        public int CustomerId { get; set; }
        public string Name { get; set; } = default!;
        public string Reason { get; set; } = default!;
    }
}
