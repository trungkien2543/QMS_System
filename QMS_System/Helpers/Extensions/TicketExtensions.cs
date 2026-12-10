using QMS_System.Exceptions;
using QMS_System.Models;

namespace QMS_System.Helpers.Extensions
{
    public static class TicketExtensions
    {
        public static void EnsureNotPendingTransfer(this Ticket ticket)
        {
            if (ticket.Status == TicketStatus.Transferred)
                throw new ConflictException($"Số {ticket.Number} đang chờ chuyển quầy, chưa thể thao tác");
        }
    }
}
