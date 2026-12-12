using QMS_System.ViewModels.FeedbackTemplate;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface IFeedbackTemplateSvc
    {
        Task<PagedResponse<FeedbackTemplateResponse>> GetListAsync(string unitCode, PagingRequest paging, FeedbackTemplateFilter filter);
        Task<FeedbackTemplateResponse> GetByCodeAsync(string unitCode, string code);
        Task<FeedbackTemplateResponse> CreateAsync(string unitCode, FeedbackTemplateCreateRequest request);
        Task<FeedbackTemplateResponse> UpdateAsync(string unitCode, string code, FeedbackTemplateUpdateRequest request);
        Task DeleteAsync(string unitCode, string code);
    }
}
