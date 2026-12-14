namespace QMS_System.ViewModels.Service
{
    public class ServiceDashboardResponse
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public int TotalTickets { get; set; }
        public double AverageWaitingMinutes { get; set; }

    }
}
