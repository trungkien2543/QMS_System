using QMS_System.ViewModels.Ticket;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Counter;
using QMS_System.Models;

namespace QMS_System.Services.Interfaces
{
    public interface ITicketSvc
    {
        Task<PagedResponse<TicketResponse>> GetListAsync(
            PagingRequest paging, TicketFilter filter, string unitCode);

        Task<List<TicketDistributionResponse>> GetTicketDistribution(string unitCode, TicketDistributionType groupBy);

        Task<byte[]> ExportAsync(TicketFilter filter, string unitCode);

        Task<TicketResponse> CreateManualAsync(CreateTicketRequest request, string unitCode);

        Task<CallTicketResponse> CallAsync(int accountId, long ticketId);

        Task<CallTicketResponse> CallNextAsync(int accountId);

        Task<TicketFinishResponse> CompleteAsync(int accountId);
        Task<TicketFinishResponse> SkipAsync(int accountId);
        Task<CallTicketResponse> RecallAsync(int accountId, string code);
        Task<SetTicketPriorityResponse> SetPriorityAsync(string unitCode, long ticketId);
    }
}
