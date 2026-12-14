using QMS_System.ViewModels.Counter;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface ICounterSvc
    {
        Task<PagedResponse<CounterListResponse>> GetCountersAsync(CounterListRequest request,string unitCode);

        Task<CounterListResponse> CreateCounterAsync(CounterCreateRequest request, string unitCode);

        Task<CounterListResponse> UpdateCounterAsync(string code, CounterUpdateRequest request, string unitCode);

        Task<CounterDetailResponse> GetCounterDetailAsync(string code, string unitCode);

        Task<PagedResponse<CounterTicketResponse>> GetCounterTicketsAsync(string code, PagingRequest request, string unitCode);

        Task<string?> FindBestCounterAsync(string serviceCode, string unitCode, string? excludeCounterCode = null);

        Task<List<CounterProcessingResponse>> GetCounterProcessingTime(string unitCode, CounterProcessingRequest request);

    }
}
