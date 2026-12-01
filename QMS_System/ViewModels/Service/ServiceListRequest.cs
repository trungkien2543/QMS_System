using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Service
{
    public class ServiceListRequest : PagingRequest
    {
        // Tìm theo mã hoặc tên dịch vụ
        [StringLength(255)]
        public string? Keyword { get; set; }

        // Lọc theo quầy
        [StringLength(50)]
        public string? CounterCode { get; set; }

        // Lọc theo trạng thái
        public ServiceStatus? Status { get; set; }
    }
}
