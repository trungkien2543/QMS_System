namespace QMS_System.ViewModels.Customer
{
    public class CustomerDetailResponse
    {
        public CustomerResponse Customer { get; set; } = default!;
        public List<CustomerTimelineResponse> Timeline { get; set; } = new();
    }
}
