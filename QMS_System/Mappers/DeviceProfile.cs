using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.Device;

namespace QMS_System.Mappers
{
    public class DeviceProfile : Profile
    {
        public DeviceProfile()
        {
            CreateMap<Service, CodeNameResponse>();
            CreateMap<Counter, CodeNameResponse>();

            // ConnectionStatus tính trong service vì phụ thuộc thời điểm hiện tại
            CreateMap<Device, DeviceResponse>()
                .ForMember(d => d.ConnectionStatus, o => o.Ignore());
        }
    }
}
