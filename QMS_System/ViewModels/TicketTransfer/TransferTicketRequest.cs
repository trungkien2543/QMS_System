using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.TransferTicket
{
    public class TransferTicketRequest
    {
        [Required(ErrorMessage = "Danh sách phiếu không được để trống")]
        [MinLength(1, ErrorMessage = "Phải chọn ít nhất 1 phiếu")]
        [MaxLength(100, ErrorMessage = "Tối đa 100 phiếu mỗi lần chuyển")]
        public List<long> TicketIds { get; set; } = new();

        [Required(ErrorMessage = "Quầy nhận không được để trống")]
        [StringLength(50)]
        public string ToCounterCode { get; set; } = default!;
    }
}
