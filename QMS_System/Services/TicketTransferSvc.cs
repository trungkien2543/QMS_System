using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.TransferTicket;

namespace QMS_System.Services
{
    public class TicketTransferSvc : ITicketTransferSvc
    {
        private const int TimeoutSeconds = 120;

        private readonly MyDBContext _db;
        private readonly IMapper _mapper;

        public TicketTransferSvc(MyDBContext db, IMapper mapper)
        {
            _db = db;
            _mapper = mapper;
        }

        // Gửi yêu cầu chuyển quầy
        public async Task<List<TicketTransferResponse>> TransferAsync(int accountId, TransferTicketRequest request)
        {
            // Kiểm tra phiên làm việc
            var session = await GetOpenSessionAsync(accountId);

            if (request.ToCounterCode == session.CounterCode)
                throw new BadRequestException("Không thể chuyển sang chính quầy đang làm việc");

            // Kiểm tra quầy nhận
            var target = await _db.Counters.AsNoTracking()
                .Where(c => c.Code == request.ToCounterCode)
                .Select(c => new
                {
                    c.Name,
                    c.Status,
                    c.OperatingStatus,
                    ServiceCodes = c.Services.Select(s => s.Code).ToList()
                })
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy quầy cần chuyển tới");

            if (target.Status != CounterStatus.Active
                || target.OperatingStatus is CounterOperatingStatus.Closed or CounterOperatingStatus.Paused)
                throw new BadRequestException($"Quầy {target.Name} đang không nhận số, vui lòng chọn quầy khác");

            // Lấy danh sách stt cần chuyển quầy
            var ticketIds = request.TicketIds.Distinct().ToList();

            // Chỉ lấy handling đang mở của ticket
            var tickets = await _db.Tickets
                .Include(t => t.TicketHandlings.Where(h => h.EndedAt == null))
                .Where(t => ticketIds.Contains(t.Id))
                .ToListAsync();

            if (tickets.Count != ticketIds.Count)
                throw new NotFoundException("Không tìm thấy một hoặc nhiều phiếu");

            var now = DateTimeOffset.UtcNow;

            foreach (var ticket in tickets)
            {
                ticket.EnsureNotPendingTransfer();

                var handling = ticket.TicketHandlings.FirstOrDefault();

                // Kiểm tra xem quầy đang xử lý có đúng quầy hiện tại
                if (handling == null || handling.CounterCode != session.CounterCode)
                    throw new BadRequestException($"Số {ticket.Number} không thuộc quầy của bạn");
                // Kiểm tra xem quầy được chuyển có làm dịch vụ này không
                if (!target.ServiceCodes.Contains(ticket.ServiceCode))
                    throw new BadRequestException($"Quầy {target.Name} không phục vụ dịch vụ của số {ticket.Number}");

                handling.Status = HandlingStatus.Transferred;
                handling.EndedAt = now;
                ticket.Status = TicketStatus.Transferred;

                _db.TicketTransfers.Add(new TicketTransfer
                {
                    TicketId = ticket.Id,
                    FromHandlingId = handling.Id,
                    FromCounterCode = session.CounterCode,
                    ToCounterCode = request.ToCounterCode,
                    RequestedByAccountId = accountId,
                    RequestedAt = now,
                    ExpiresAt = now.AddSeconds(TimeoutSeconds)
                });
            }

            await _db.SaveChangesSafeAsync();

            return await GetPendingResponsesAsync(ticketIds);
        }

        // Quầy nhận xem các yêu cầu đang chờ
        public async Task<List<TicketTransferResponse>> GetIncomingAsync(int accountId)
        {
            var session = await GetOpenSessionAsync(accountId);

            return await _db.TicketTransfers.AsNoTracking()
                .Where(t => t.ToCounterCode == session.CounterCode
                         && t.Status == TicketTransferStatus.Pending)
                .OrderBy(t => t.RequestedAt)
                .ProjectTo<TicketTransferResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        public async Task<List<TicketTransferResponse>> AcceptAsync(int accountId, AcceptTransferRequest request)
        {
            var ids = request.TransferIds.Distinct().ToList();

            // Kiểm tra các yêu cầu đó có được phép phản hồi không
            var transfers = await LoadRespondableAsync(accountId, ids);

            // Chấp nhận từng yêu cầu
            foreach (var transfer in transfers)
                Resolve(transfer, TicketTransferStatus.Accepted, accountId);

            await _db.SaveChangesSafeAsync();

            return await GetResponsesAsync(ids);
        }

        public async Task<List<TicketTransferResponse>> RejectAsync(int accountId, RejectTransferRequest request)
        {
            var ids = request.TransferIds.Distinct().ToList();
            var transfers = await LoadRespondableAsync(accountId, ids);

            // validate cho chuỗi lý do
            var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();

            foreach (var transfer in transfers)
                Resolve(transfer, TicketTransferStatus.Rejected, accountId, reason);

            await _db.SaveChangesSafeAsync();

            return await GetResponsesAsync(ids);
        }

        // Gọi trước khi đóng quầy
        // Mục đích không cho quầy đóng khi mà còn yêu cầu chuyển đến chưa hết hạn
        public async Task EnsureCanCloseAsync(string counterCode)
        {
            var now = DateTimeOffset.UtcNow;

            // Yêu cầu quá 120 giây coi như đã tự nhận, không còn chặn đóng quầy
            var fromNames = await _db.TicketTransfers.AsNoTracking()
                .Where(t => t.ToCounterCode == counterCode
                         && t.Status == TicketTransferStatus.Pending
                         && t.ExpiresAt > now)
                .Select(t => t.FromCounter.Name)
                .Distinct()
                .ToListAsync();

            if (fromNames.Count > 0)
                throw new ConflictException(
                    $"Không thể thực hiện đóng quầy. Bạn đang có yêu cầu nhận chuyển quầy từ quầy dịch vụ {string.Join(", ", fromNames)}");
        }

        // Worker gọi định kỳ: yêu cầu quá 120 giây thì tự nhận cho quầy được chuyển
        public async Task ProcessExpiredAsync()
        {
            var now = DateTimeOffset.UtcNow;

            // Tìm các yêu cầu hết hạn
            var transfers = await _db.TicketTransfers
                .Include(t => t.Ticket)
                .Include(t => t.ToCounter)
                .Where(t => t.Status == TicketTransferStatus.Pending
                         && t.ExpiresAt <= now
                         && t.Ticket.Status == TicketStatus.Transferred)
                .Take(100)
                .ToListAsync();

            foreach (var transfer in transfers)
            {
                // Chỉ trả về khi quầy bị vô hiệu hóa hẳn; Paused/Closed vẫn tự nhận
                if (transfer.ToCounter.Status == CounterStatus.Active)
                    Resolve(transfer, TicketTransferStatus.AutoAccepted, null);
                else
                    Resolve(transfer, TicketTransferStatus.Rejected, null,
                        $"Quầy {transfer.ToCounter.Name} đang không hoạt động, tự động trả về quầy yêu cầu");
            }

            await _db.SaveChangesSafeAsync();
        }

        // Chốt yêu cầu: tiếp nhận (tay hoặc tự động) thì giao cho quầy nhận, từ chối thì trả về quầy yêu cầu
        private void Resolve(TicketTransfer transfer, TicketTransferStatus status, int? accountId, string? reason = null)
        {
            // Xác định yêu cầu có phải chấp nhận hay không
            var accepted = status is TicketTransferStatus.Accepted or TicketTransferStatus.AutoAccepted;

            transfer.Status = status;
            transfer.RespondedAt = DateTimeOffset.UtcNow;
            transfer.RespondedByAccountId = accountId;
            transfer.RejectReason = reason;
            transfer.Ticket.Status = TicketStatus.Waiting;

            _db.TicketHandlings.Add(new TicketHandling
            {
                TicketId = transfer.TicketId,
                CounterCode = accepted ? transfer.ToCounterCode : transfer.FromCounterCode,
                Status = HandlingStatus.Assigned,
                TransferredFromHandlingId = accepted ? transfer.FromHandlingId : null
            });
        }

        // Nạp các yêu cầu và kiểm tra quầy của người gọi có quyền phản hồi
        private async Task<List<TicketTransfer>> LoadRespondableAsync(int accountId, List<long> ids)
        {
            var session = await GetOpenSessionAsync(accountId);

            var transfers = await _db.TicketTransfers
                .Include(t => t.Ticket)
                .Where(t => ids.Contains(t.Id))
                .ToListAsync();

            if (transfers.Count != ids.Count)
                throw new NotFoundException("Không tìm thấy một hoặc nhiều yêu cầu chuyển quầy");

            foreach (var transfer in transfers)
            {
                if (transfer.ToCounterCode != session.CounterCode)
                    throw new ForbiddenException("Yêu cầu chuyển quầy này không gửi tới quầy của bạn");

                if (transfer.Status != TicketTransferStatus.Pending
                    || transfer.Ticket.Status != TicketStatus.Transferred)
                    throw new ConflictException($"Yêu cầu chuyển số {transfer.Ticket.Number} đã được xử lý");
            }

            return transfers;
        }

        private async Task<CounterSession> GetOpenSessionAsync(int accountId)
        {
            return await _db.CounterSessions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.AccountId == accountId && s.EndedAt == null)
                ?? throw new BadRequestException("Bạn chưa mở phiên làm việc tại quầy nào");
        }

        private async Task<List<TicketTransferResponse>> GetResponsesAsync(List<long> ids)
        {
            return await _db.TicketTransfers.AsNoTracking()
                .Where(t => ids.Contains(t.Id))
                .OrderBy(t => t.RequestedAt)
                .ProjectTo<TicketTransferResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        private async Task<List<TicketTransferResponse>> GetPendingResponsesAsync(List<long> ticketIds)
        {
            return await _db.TicketTransfers.AsNoTracking()
                .Where(t => ticketIds.Contains(t.TicketId) && t.Status == TicketTransferStatus.Pending)
                .OrderBy(t => t.RequestedAt)
                .ProjectTo<TicketTransferResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }
    }
}