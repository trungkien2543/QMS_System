namespace QMS_System.ViewModels.Counter
{
    public class CounterProcessingResponse
    {
        public string CounterCode { get; set; } = default!;
        public int TotalCompleted { get; set; }
        public double AverageProcessingMinutes { get; set; }
    }
}
