namespace QMS_System.ViewModels.Ticket
{
    public class TicketDistributionResponse
    {
        public int Key { get; set; }            // giờ 0-23, hoặc 1-7 (Thứ 2 = 1, Chủ nhật = 7)
        public string Label { get; set; } = default!;
        public int TotalTickets { get; set; }
        public double Percentage { get; set; }  // % trên tổng số phiếu
    }
}
