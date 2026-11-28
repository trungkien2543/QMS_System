using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Service
{
    public class ServiceCreateRequest
    {
        [Required(ErrorMessage = "Mã dịch vụ không được để trống")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string Code { get; set; } = default!;

        [Required(ErrorMessage = "Tên dịch vụ không được để trống")]
        [StringLength(255)]
        public string Name { get; set; } = default!;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Thời gian xử lý không hợp lệ")]
        public int AverageProcessingSeconds { get; set; }

        [EnumDataType(typeof(CounterAssignmentMode))]
        public CounterAssignmentMode CounterAssignmentMode { get; set; } = CounterAssignmentMode.AtIssue;

        [EnumDataType(typeof(ServiceStatus))]
        public ServiceStatus Status { get; set; } = ServiceStatus.Active;

        public IFormFile? ImageFile { get; set; }
    }
}
