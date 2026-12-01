using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Device
{
    public class CreateDeviceRequest
    {
        [Required(ErrorMessage = "Mã thiết bị không được để trống")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string Code { get; set; } = default!;

        [Required(ErrorMessage = "Tên thiết bị không được để trống")]
        [StringLength(100)]
        public string Name { get; set; } = default!;

        [EnumDataType(typeof(DeviceType), ErrorMessage = "Loại thiết bị không hợp lệ")]
        public DeviceType Type { get; set; }

        [EnumDataType(typeof(DeviceStatus), ErrorMessage = "Trạng thái không hợp lệ")]
        public DeviceStatus Status { get; set; } = DeviceStatus.Active;

        [StringLength(45)]
        public string? IpAddress { get; set; }

        [Range(0, 100, ErrorMessage = "Âm lượng phải từ 0 đến 100")]
        public int Volume { get; set; } = 50;

        // Chỉ dành cho màn hình trung tâm và màn hình quầy
        public bool? ShowQueue { get; set; }

        public List<string> ServiceCodes { get; set; } = new();

        public List<string> CounterCodes { get; set; } = new();
    }
}
