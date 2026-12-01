using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Device
{
    public class UpdateDeviceVolumeRequest
    {
        [Required(ErrorMessage = "Danh sách thiết bị không được để trống")]
        [MinLength(1, ErrorMessage = "Phải chọn ít nhất 1 thiết bị")]
        public List<string> Codes { get; set; } = new();

        [Range(0, 100, ErrorMessage = "Âm lượng phải từ 0 đến 100")]
        public int Volume { get; set; }
    }
}
