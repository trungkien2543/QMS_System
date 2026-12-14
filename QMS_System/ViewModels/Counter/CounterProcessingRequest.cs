namespace QMS_System.ViewModels.Counter
{
    public class CounterProcessingRequest
    {
        public DateTime? From { get; set; }   // lọc theo ngày bắt đầu xử lý
        public DateTime? To { get; set; }
    }
}
