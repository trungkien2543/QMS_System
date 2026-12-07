using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Ticket
{
    public class CreateTicketRequest
    {
        [Required(ErrorMessage = "Vui lòng chọn dịch vụ")]
        public string ServiceCode { get; set; } = default!;
    }
}
