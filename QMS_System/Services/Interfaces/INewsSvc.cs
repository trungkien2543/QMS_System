using QMS_System.ViewModels.News;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface INewsSvc
    {
        Task<PagedResponse<NewsListItemResponse>> GetListAsync(string unitCode, PagingRequest paging, NewsFilter filter);
        Task<NewsDetailResponse> GetByIdAsync(string unitCode, int id);
        Task<NewsDetailResponse> CreateAsync(string unitCode, int accountId, NewsCreateRequest request);
        Task<NewsDetailResponse> UpdateAsync(string unitCode, int accountId, int id, NewsUpdateRequest request);
        Task DeleteAsync(string unitCode, int id);
        Task<NewsDeleteManyResponse> DeleteManyAsync(string unitCode, NewsDeleteManyRequest request);

        Task<PagedResponse<NewsAppResponse>> GetAppListAsync(string unitCode, PagingRequest paging);
        Task<NewsAppDetailResponse> GetAppByIdAsync(string unitCode, int id);
    }
}
