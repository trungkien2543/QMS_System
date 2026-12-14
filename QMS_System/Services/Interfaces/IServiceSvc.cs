using QMS_System.ViewModels.Service;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface IServiceSvc
    {
        Task<PagedResponse<ServiceListResponse>> GetListAsync(string unitCode, ServiceListRequest request);
        Task<ServiceDetailResponse> GetDetailAsync(string unitCode, ServiceTicketFilterRequest filter);
        Task<ServiceListResponse> CreateAsync(string unitCode, ServiceCreateRequest request);
        Task<ServiceListResponse> UpdateAsync(string unitCode, string code, ServiceUpdateRequest request);

        Task<List<ServiceDashboardResponse>> GetServiceDashboard(string unitCode, ServiceDashboardRequest request);

    }
}
