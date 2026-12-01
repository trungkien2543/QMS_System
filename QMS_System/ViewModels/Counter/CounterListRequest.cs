using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Counter
{
    public class CounterListRequest : PagingRequest
    {

        // Tìm theo mã hoặc tên quầy
        [StringLength(255)]
        public string? Keyword { get; set; }

        // Lọc theo trạng thái
        public CounterStatus? Status { get; set; }

        // Lọc theo trạng thái hoạt động
        public CounterOperatingStatus? OperatingStatus { get; set; }
    }
}
