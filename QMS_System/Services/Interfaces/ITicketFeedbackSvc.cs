using QMS_System.ViewModels.Feedback;
using QMS_System.ViewModels;
using QMS_System.ViewModels.TicketFeedback;

namespace QMS_System.Services.Interfaces
{
    public interface ITicketFeedbackSvc
    {
        Task<PagedResponse<TicketFeedbackResponse>> GetListAsync(string unitCode, PagingRequest paging, TicketFeedbackFilter filter);
        Task<TicketFeedbackResponse> GetByIdAsync(string unitCode, long id);
        Task<TicketFeedbackResponse> CreateAsync(string unitCode, TicketFeedbackCreateRequest request);
        Task<TicketFeedbackResponse> UpdateAsync(string unitCode, long id, TicketFeedbackUpdateRequest request);
        Task DeleteAsync(string unitCode, long id);
        Task<TicketFeedbackLookupResponse> LookupAsync(string unitCode, TicketFeedbackLookupRequest request);

        Task<byte[]> ExportAsync(string unitCode, TicketFeedbackFilter filter);
    }
}
