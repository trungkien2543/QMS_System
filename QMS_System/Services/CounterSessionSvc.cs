using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Helpers.Extensions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Counter;
using QMS_System.ViewModels.CounterSession;

namespace QMS_System.Services
{
    public class CounterSessionSvc : ICounterSessionSvc
    {
        private readonly MyDBContext _db;
        private readonly IMapper _mapper;
        private readonly ITicketTransferSvc _ticketTransferSvc;

        public CounterSessionSvc(MyDBContext db, IMapper mapper, ITicketTransferSvc ticketTransferSvc)
        {
            _db = db;
            _mapper = mapper;
            _ticketTransferSvc = ticketTransferSvc;
        }

        public async Task<List<MyCounterResponse>> GetMyCountersAsync(int accountId)
        {

            // Lấy danh sách các quầy được phân công cho account
            var counters = await _db.Counters
                .AsNoTracking()
                .Where(c => c.Accounts.Any(a => a.Id == accountId))
                .OrderBy(c => c.Code)
                .ProjectTo<MyCounterResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            // TÌm xem user đang đăng nhập vào quầy nào 
            var mySessionCounter = await _db.CounterSessions
                .Where(s => s.AccountId == accountId && s.EndedAt == null)
                .Select(s => s.CounterCode)
                .FirstOrDefaultAsync();

            foreach (var item in counters)
            {
                item.IsCurrentSession = item.Code == mySessionCounter;
                item.AccessState = GetAccessState(item);
            }

            return counters;
        }


        public async Task<OpenCounterSessionResponse> OpenAsync(int accountId, string counterCode)
        {
            var counter = await _db.Counters
                                .Include(c => c.Accounts.Where(a => a.Id == accountId))
                                .FirstOrDefaultAsync(c => c.Code == counterCode)
                                ?? throw new NotFoundException("Không tìm thấy quầy");

            if (counter.Accounts.Count == 0)
                throw new ForbiddenException("Quầy này chưa được phân công cho tài khoản");

            if (counter.Status != CounterStatus.Active)
                throw new BadRequestException("Quầy đang ngưng hoạt động");

            // Tìm 2 loại session là :
            // 1. Session đang làm việc ở quầy định vào
            // 2. Session ở quầy hiện tại mình đang làm việc nếu có
            var openSessions = await _db.CounterSessions
                .Include(s => s.Account)
                .Where(s => s.EndedAt == null
                         && (s.CounterCode == counterCode || s.AccountId == accountId))
                .ToListAsync();

            // Đã đang ở quầy này rồi thì trả lại session hiện tại
            var current = openSessions.FirstOrDefault(
                s => s.AccountId == accountId && s.CounterCode == counterCode);

            if (current != null)
                return _mapper.Map<OpenCounterSessionResponse>(current);

            // Lấy mốc để dùng cho việc mở session mới và đóng session cũ
            var now = DateTimeOffset.UtcNow;

            // Tìm ng đang ngồi tại quầy nếu có
            var replacedStaffName = openSessions
                .FirstOrDefault(s => s.CounterCode == counterCode)?.Account.FullName;

            // Quầy cũ của chính account (khi đổi quầy), tối đa 1 quầy
            var oldCounterCode = openSessions
                                .FirstOrDefault(s => s.AccountId == accountId && s.CounterCode != counterCode)
                                ?.CounterCode;

            // Mở một transaction trong database
            await using var tx = await _db.Database.BeginTransactionAsync();

            // Bước 1: kết thúc session cũ trước để không vướng unique index
            foreach (var s in openSessions)
                s.EndedAt = now;

            if (oldCounterCode != null)
            {
                var oldCounter = await _db.Counters.FirstAsync(c => c.Code == oldCounterCode);
                oldCounter.OperatingStatus = CounterOperatingStatus.Offline;
            }

            await _db.SaveChangesSafeAsync();

            // Bước 2: mở session mới
            var session = new CounterSession
            {
                AccountId = accountId,
                CounterCode = counterCode,
                StartedAt = now
            };
            _db.CounterSessions.Add(session);

            // Quầy trống: người vào chưa bấm mở quầy nên để Closed
            // Quầy đã có người: người vào sau tiếp quản, giữ nguyên trạng thái
            if (replacedStaffName == null)
                counter.OperatingStatus = CounterOperatingStatus.Closed;

            await _db.SaveChangesSafeAsync();
            await tx.CommitAsync();

            return new OpenCounterSessionResponse
            {
                SessionId = session.Id,
                CounterCode = counter.Code,
                CounterName = counter.Name,
                StartedAt = session.StartedAt,
                ReplacedStaffName = replacedStaffName
            };
        }

        public async Task<CounterReceivingResponse> SetReceivingAsync(int accountId, bool isReceiving)
        {
            var session = await _db.CounterSessions
                .Include(s => s.Counter)
                .FirstOrDefaultAsync(s => s.AccountId == accountId && s.EndedAt == null)
                ?? throw new BadRequestException("Bạn chưa truy cập quầy nào, vui lòng mở phiên làm việc trước");

            var counter = session.Counter;

            if (isReceiving)
            {
                // Đang nhận số rồi thì giữ nguyên
                if (counter.OperatingStatus != CounterOperatingStatus.Processing)
                {
                    if (counter.OperatingStatus != CounterOperatingStatus.Paused)
                        throw new BadRequestException("Quầy chưa mở, không thể bật nhận số");

                    counter.OperatingStatus = CounterOperatingStatus.Processing;
                    counter.PausedAt = null;
                    await _db.SaveChangesSafeAsync();
                }
            }
            else
            {
                // Đang ngưng rồi thì giữ nguyên
                if (counter.OperatingStatus != CounterOperatingStatus.Paused)
                {
                    if (counter.OperatingStatus != CounterOperatingStatus.Processing)
                        throw new BadRequestException("Quầy chưa mở, không thể ngưng nhận số");

                    counter.OperatingStatus = CounterOperatingStatus.Paused;
                    counter.PausedAt = DateTimeOffset.UtcNow;
                    await _db.SaveChangesSafeAsync();
                }
            }

            return _mapper.Map<CounterReceivingResponse>(counter);
        }

        public async Task SetCounterOpenAsync(int accountId, bool isOpen)
        {
            var counter = await _db.GetWorkingCounterAsync(accountId);

            var isCurrentlyOpen = counter.OperatingStatus is CounterOperatingStatus.Processing
                                                          or CounterOperatingStatus.Paused;

            if (isOpen == isCurrentlyOpen)
                throw new ConflictException(isCurrentlyOpen ? "Quầy đang mở" : "Quầy đã đóng");

            if (isOpen)
            {
                if (counter.Status != CounterStatus.Active)
                    throw new BadRequestException($"Quầy {counter.Name} đang không hoạt động");

                counter.OperatingStatus = CounterOperatingStatus.Processing;
            }
            else
            {
                // Đang có yêu cầu nhận chuyển quầy chưa phản hồi
                await _ticketTransferSvc.EnsureCanCloseAsync(counter.Code);

                // Còn số cần xử lý
                var remaining = await _db.TicketHandlings
                    .CountAsync(h => h.CounterCode == counter.Code && h.EndedAt == null);

                if (remaining > 0)
                    throw new ConflictException(
                        $"Quầy còn {remaining} số cần xử lý, vui lòng hủy hoặc chuyển quầy các số này trước khi đóng quầy");

                counter.OperatingStatus = CounterOperatingStatus.Closed;
            }

            await _db.SaveChangesSafeAsync();
        }


        // ========================== private method ===============================

        // Xác định trạng thái quầy có người làm việc không
        private static CounterAccessState GetAccessState(MyCounterResponse counter)
        {
            // Không có ai truy cập
            if (counter.CurrentStaffName == null)
                return CounterAccessState.Vacant;

            // Có người truy cập nhưng quầy đang đóng
            if (counter.OperatingStatus is CounterOperatingStatus.Closed or CounterOperatingStatus.Offline)
                return CounterAccessState.Closed;

            // Có người truy cập và quầy đã mở (đang xử lý hoặc ngưng tiếp nhận)
            return CounterAccessState.Opened;
        }


    }
}
