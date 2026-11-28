using QMS_System.ViewModels.Service;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface IServiceSvc
    {
        Task<PagedResponse<ServiceListResponse>> GetListAsync(int accountId, ServiceListRequest request);
        Task<ServiceDetailResponse> GetDetailAsync(string code, ServiceTicketFilterRequest filter);
        Task<ServiceListResponse> CreateAsync(int accountId, ServiceCreateRequest request);
        Task<ServiceListResponse> UpdateAsync(int accountId, string code, ServiceUpdateRequest request);

    }
}
