using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Counter
{
    public class CounterUpdateRequest
    {
        [StringLength(100)]
        public string? Name { get; set; }

        // Gửi "" để xóa mô tả, không gửi/null để giữ nguyên
        [StringLength(500)]
        public string? Description { get; set; }

        public CounterStatus? Status { get; set; }

        // null: giữ nguyên | []: bỏ hết dịch vụ | [...]: thay bằng danh sách mới
        public List<string>? ServiceCodes { get; set; }
    }
}
