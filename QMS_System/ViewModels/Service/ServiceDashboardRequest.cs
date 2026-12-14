namespace QMS_System.ViewModels.Service
{
    public class ServiceDashboardRequest
    {
        // Thời gian cấp
        public DateTimeOffset? IssuedFrom { get; set; }
        public DateTimeOffset? IssuedTo { get; set; }
    }

}
