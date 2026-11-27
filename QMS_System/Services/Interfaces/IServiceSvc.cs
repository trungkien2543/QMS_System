using QMS_System.ViewModels.Service;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface IServiceSvc
    {
        Task<PagedResponse<ServiceListResponse>> GetListAsync(int accountId, ServiceListRequest request);
    }
}
