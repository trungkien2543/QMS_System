using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Device
{
    public class UpdateDeviceRequest
    {
        [StringLength(100)]
        public string? Name { get; set; }

        [EnumDataType(typeof(DeviceType), ErrorMessage = "Loại thiết bị không hợp lệ")]
        public DeviceType? Type { get; set; }

        [EnumDataType(typeof(DeviceStatus), ErrorMessage = "Trạng thái không hợp lệ")]
        public DeviceStatus? Status { get; set; }

        // Không gửi: giữ nguyên; gửi chuỗi rỗng: xóa IP
        [StringLength(45)]
        public string? IpAddress { get; set; }

        [Range(0, 100, ErrorMessage = "Âm lượng phải từ 0 đến 100")]
        public int? Volume { get; set; }

        // Chỉ dành cho CenterScreen và CounterScreen
        public bool? ShowQueue { get; set; }

        // Không gửi: giữ nguyên; gửi danh sách (kể cả rỗng): thay toàn bộ
        public List<string>? ServiceCodes { get; set; }

        public List<string>? CounterCodes { get; set; }
    }
}
