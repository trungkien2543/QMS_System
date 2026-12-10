using QMS_System.ViewModels.TransferTicket;

namespace QMS_System.Services.Interfaces
{
    public interface ITicketTransferSvc
    {
        Task<List<TicketTransferResponse>> TransferAsync(int accountId, TransferTicketRequest request);
        Task<List<TicketTransferResponse>> GetIncomingAsync(int accountId);
        Task<List<TicketTransferResponse>> AcceptAsync(int accountId, AcceptTransferRequest request);
        Task<List<TicketTransferResponse>> RejectAsync(int accountId, RejectTransferRequest request);
        Task EnsureCanCloseAsync(string counterCode);
        Task ProcessExpiredAsync();
    }
}
