using QMS_System.Models;
using QMS_System.ViewModels.TicketNumberRule;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface ITicketNumberingRuleSvc
    {
        Task<PagedResponse<TicketNumberingRuleResponse>> GetListAsync(
            PagingRequest paging, TicketNumberingRuleFilter filter, string unitCode);

        Task<TicketNumberingRuleResponse> GetByIdAsync(int id, string unitCode);

        Task<TicketNumberingRuleResponse> CreateAsync(
            CreateTicketNumberingRuleRequest request, string unitCode);

        Task<TicketNumberingRuleResponse> UpdateAsync(
            int id, UpdateTicketNumberingRuleRequest request, string unitCode);

        Task DeleteAsync(int id, string unitCode);

        // Xem thử: gửi mã dịch vụ, trả về số kế tiếp (không tăng bộ đếm)
        Task<PreviewTicketNumberingResponse> PreviewAsync(string serviceCode);

        // Phải gọi bên trong transaction của lúc tạo Ticket
        Task<string> GenerateNumberAsync(string serviceCode);
    }
}
