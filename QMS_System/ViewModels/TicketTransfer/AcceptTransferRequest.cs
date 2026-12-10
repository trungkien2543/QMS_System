using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.TransferTicket
{
    public class AcceptTransferRequest
    {
        [Required(ErrorMessage = "Danh sách yêu cầu không được để trống")]
        [MinLength(1, ErrorMessage = "Phải chọn ít nhất 1 yêu cầu")]
        [MaxLength(100)]
        public List<long> TransferIds { get; set; } = new();
    }
}
