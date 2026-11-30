using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Counter
{
    public class CounterListRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Trang phải lớn hơn hoặc bằng 1")]
        public int Page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "Kích thước trang từ 1 đến 100")]
        public int PageSize { get; set; } = 10;

        // Tìm theo mã hoặc tên quầy
        [StringLength(255)]
        public string? Keyword { get; set; }

        // Lọc theo trạng thái
        public CounterStatus? Status { get; set; }

        // Lọc theo trạng thái hoạt động
        public CounterOperatingStatus? OperatingStatus { get; set; }
    }
}
