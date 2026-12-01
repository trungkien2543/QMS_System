using QMS_System.ViewModels.Device;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface IDeviceSvc
    {
        Task<PagedResponse<DeviceResponse>> GetListAsync(string unitCode, DeviceFilterRequest request);
        Task<DeviceResponse> GetByCodeAsync(string unitCode, string code);
        Task<DeviceResponse> CreateAsync(string unitCode, CreateDeviceRequest request);
    }
}
