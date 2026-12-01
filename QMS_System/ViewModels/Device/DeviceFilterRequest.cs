using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Device
{
    public class DeviceFilterRequest : PagingRequest
    {
        [StringLength(255)]
        public string? Keyword { get; set; }

        public DeviceStatus? Status { get; set; }

        public DeviceConnectionStatus? ConnectionStatus { get; set; }
    }

}
