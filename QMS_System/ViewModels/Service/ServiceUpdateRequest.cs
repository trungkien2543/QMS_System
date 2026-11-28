using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Service
{
    public class ServiceUpdateRequest
    {
        [Required(ErrorMessage = "Tên dịch vụ không được để trống")]
        [StringLength(255)]
        public string Name { get; set; } = default!;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Thời gian xử lý không hợp lệ")]
        public int AverageProcessingSeconds { get; set; }

        [EnumDataType(typeof(CounterAssignmentMode))]
        public CounterAssignmentMode CounterAssignmentMode { get; set; }

        [EnumDataType(typeof(ServiceStatus))]
        public ServiceStatus Status { get; set; }

        public List<string> CounterCodes { get; set; } = new();

        // Không gửi ImageFile thì giữ ảnh cũ; RemoveImage = true thì xóa ảnh
        public IFormFile? ImageFile { get; set; }
        public bool RemoveImage { get; set; }
    }
}
