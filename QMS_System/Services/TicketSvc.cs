using AutoMapper;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Ticket;
using QMS_System.ViewModels;
using AutoMapper.QueryableExtensions;
using ClosedXML.Excel;
using QMS_System.Helpers;
using Microsoft.Extensions.Caching.Memory;
using DotNetEnv;
using QMS_System.Helpers.Extensions;
using DocumentFormat.OpenXml.InkML;
using QMS_System.ViewModels.Counter;
using DocumentFormat.OpenXml.Drawing;

namespace QMS_System.Services
{
    public class TicketSvc : ITicketSvc
    {
        private const int MaxExportRows = 50000;

        private readonly MyDBContext _db;
        private readonly IMapper _mapper;
        private readonly ITicketNumberingRuleSvc _numberingSvc;
        private readonly IMemoryCache _cache;
        private readonly string _audioFolder;
        private readonly ICounterSvc _counterSvc;

        public TicketSvc(
            MyDBContext db,
            IMapper mapper,
            ITicketNumberingRuleSvc numberingSvc,
            ICounterSvc counterSvc,
            IMemoryCache cache,
            IWebHostEnvironment env)
        {
            _db = db;
            _mapper = mapper;
            _numberingSvc = numberingSvc;
            _counterSvc = counterSvc;
            _cache = cache;
            _audioFolder = System.IO.Path.Combine(env.ContentRootPath, "QMS_Voice");
        }

        // ===== Danh sách =====

        public async Task<PagedResponse<TicketResponse>> GetListAsync(PagingRequest paging, TicketFilter filter, string unitCode)
        {
            var query = BuildQuery(filter, unitCode);

            var totalItems = await query.CountAsync();

            var ordered = filter.PriorityFirst
                ? query
                    .OrderByDescending(t => t.IsPriority && t.Status == TicketStatus.Waiting)
                    .ThenByDescending(t => t.IssuedAt)
                    .ThenByDescending(t => t.Id)
                : query
                    .OrderByDescending(t => t.IssuedAt)
                    .ThenByDescending(t => t.Id);

            var items = await ordered
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<TicketResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<TicketResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = totalItems
            };
        }

        // Hàm dể lấy dữ liệu cho việc vẽ biểu đồ trên dashboard
        public async Task<List<TicketDistributionResponse>> GetTicketDistribution(
            string unitCode, TicketDistributionType groupBy)
        {
            // Chỉ lấy IssuedAt, đổi sang giờ Việt Nam rồi nhóm trong bộ nhớ
            var issuedTimes = (await _db.Tickets
                    .AsNoTracking()
                    .Where(t => t.Service.UnitCode == unitCode)
                    .Select(t => t.IssuedAt)
                    .ToListAsync())
                .Select(x => x.ToOffset(TimeHelper.Offset))
                .ToList();

            var total = issuedTimes.Count;
            var isHour = groupBy == TicketDistributionType.Hour;

            var countMap = (isHour
                    ? issuedTimes.GroupBy(x => x.Hour)
                    : issuedTimes.GroupBy(x => x.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)x.DayOfWeek))
                .ToDictionary(g => g.Key, g => g.Count());

            var keys = isHour ? Enumerable.Range(0, 24) : Enumerable.Range(1, 7);

            var result = new List<TicketDistributionResponse>();

            foreach (var k in keys)
            {
                var count = countMap.GetValueOrDefault(k, 0);

                string label;
                if (isHour) label = $"{k:00}:00 - {k:00}:59";
                else if (k == 7) label = "Chủ nhật";
                else label = $"Thứ {k + 1}";

                result.Add(new TicketDistributionResponse
                {
                    Key = k,
                    Label = label,
                    TotalTickets = count,
                    Percentage = total == 0 ? 0 : Math.Round(count * 100.0 / total, 2)
                });
            }

            return result;
        }


        // ===== Xuất xlsx theo bộ lọc đang áp dụng =====

        public async Task<byte[]> ExportAsync(TicketFilter filter, string unitCode)
        {
            var query = BuildQuery(filter, unitCode);

            var total = await query.CountAsync();
            if (total > MaxExportRows)
            {
                throw new BadRequestException(
                    $"Có {total} phiếu, vượt quá giới hạn {MaxExportRows} dòng. Vui lòng thu hẹp bộ lọc");
            }

            var items = await query
                .OrderByDescending(t => t.IssuedAt)
                .ThenByDescending(t => t.Id)
                .ProjectTo<TicketResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Danh sách phiếu");

            string[] headers =
            {
                "STT", "Số phiếu", "Người xử lý", "Thời gian cấp", "Thời gian bắt đầu xử lý",
                "Thời gian hoàn tất", "Dịch vụ", "Người thực hiện", "Quầy dịch vụ",
                "Trạng thái", "Lý do hủy"
            };

            for (var c = 0; c < headers.Length; c++)
            {
                sheet.Cell(1, c + 1).Value = headers[c];
            }

            var header = sheet.Range(1, 1, 1, headers.Length);
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.LightGray;

            for (var i = 0; i < items.Count; i++)
            {
                var r = i + 2;
                var t = items[i];

                sheet.Cell(r, 1).Value = i + 1;
                sheet.Cell(r, 2).Value = t.Number;
                sheet.Cell(r, 3).Value = t.StaffName ?? "";
                sheet.Cell(r, 4).Value = TimeHelper.FormatTime(t.IssuedAt);
                sheet.Cell(r, 5).Value = TimeHelper.FormatTime(t.StartedAt);
                sheet.Cell(r, 6).Value = TimeHelper.FormatTime(t.CompletedAt);
                sheet.Cell(r, 7).Value = $"{t.ServiceName} ({t.ServiceCode})";
                sheet.Cell(r, 8).Value = t.CustomerName ?? "";
                sheet.Cell(r, 9).Value = t.CounterName ?? "";
                sheet.Cell(r, 10).Value = StatusText(t.Status);
                sheet.Cell(r, 11).Value = t.ReasonCancelled ?? "";
            }

            sheet.Columns().AdjustToContents();
            sheet.SheetView.FreezeRows(1);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // ===== Cấp số thủ công =====

        public async Task<TicketResponse> CreateManualAsync(CreateTicketRequest request, string unitCode)
        {
            var service = await _db.Services
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Code == request.ServiceCode && s.UnitCode == unitCode)
                ?? throw new NotFoundException("Không tìm thấy dịch vụ");

            // 1. Trạng thái dịch vụ
            if (service.Status != ServiceStatus.Active)
            {
                throw new BadRequestException("Dịch vụ đang ngừng hoạt động, không thể cấp số");
            }

            // 2. Ngoài giờ làm việc (08:00 - 17:00)
            if (!TimeHelper.IsWithinWorkingHours(DateTimeOffset.UtcNow))
            {
                throw new BadRequestException("Hiện đã ngoài giờ làm việc (08:00 - 17:00), không thể cấp số");
            }

            // 3-4. Chọn quầy (giữ nguyên)
            var counterCode = await _counterSvc.FindBestCounterAsync(service.Code, unitCode)
                ?? throw new BadRequestException("Hiện không có quầy nào đang làm việc để phục vụ dịch vụ này");

            // Đếm số STT đang chờ xử lý của dịch vụ trong ngày, TRƯỚC khi thêm phiếu mới
            var todayStartUtc = TimeHelper.TodayStartUtc();
            var waitingCount = await _db.Tickets
                .AsNoTracking()
                .CountAsync(t => t.ServiceCode == service.Code
                              && t.Status == TicketStatus.Waiting
                              && t.IssuedAt >= todayStartUtc);

            // TG dự kiến = TG xử lý TB / lần × số STT đang chờ
            var estimatedWaitSeconds = service.AverageProcessingSeconds * waitingCount;

            // 5. Cấp số
            var number = await _numberingSvc.GenerateNumberAsync(service.Code);

            var issuedAt = DateTimeOffset.UtcNow;

            var ticket = new Ticket
            {
                Number = number,
                Status = TicketStatus.Waiting,
                ServiceCode = service.Code,
                IssuedAt = issuedAt,
                BookingId = null
            };

            // Chỉ phân quầy ngay khi dịch vụ cài đặt phân khi cấp; AtCall thì để lúc gọi
            if (service.CounterAssignmentMode == CounterAssignmentMode.AtIssue)
            {
                ticket.TicketHandlings.Add(new TicketHandling
                {
                    Status = HandlingStatus.Assigned,
                    CallCount = 0,
                    CounterCode = counterCode,
                    CounterSessionId = null
                });
            }

            _db.Tickets.Add(ticket);
            await _db.SaveChangesSafeAsync();   // phiếu và handling lưu cùng một lần

            var response = await _db.Tickets
                                .AsNoTracking()
                                .Where(t => t.Id == ticket.Id)
                                .ProjectTo<TicketResponse>(_mapper.ConfigurationProvider)
                                .FirstAsync();

            response.EstimatedWaitSeconds = service.AverageProcessingSeconds * waitingCount;
            response.EstimatedServeAt = ticket.IssuedAt.AddSeconds(response.EstimatedWaitSeconds);

            return response;
        }

        // ====== Gọi số ===============
        public async Task<CallTicketResponse> CallAsync(int accountId, long ticketId)
        {
            // Quầy gọi số là quầy của session đang mở
            var session = await _db.CounterSessions
                .Include(s => s.Counter)
                .FirstOrDefaultAsync(s => s.AccountId == accountId && s.EndedAt == null)
                ?? throw new BadRequestException("Bạn chưa truy cập quầy nào, vui lòng mở phiên làm việc trước");

            var counter = session.Counter;

            // Thay điều kiện kiểm tra trạng thái quầy cũ
            if (counter.OperatingStatus is not (CounterOperatingStatus.Processing or CounterOperatingStatus.Paused))
                throw new BadRequestException("Quầy chưa mở, vui lòng mở quầy trước khi gọi số");

            // Tìm số thứ tự 
            var ticket = await _db.Tickets
                .Include(t => t.TicketHandlings.Where(h => h.EndedAt == null))
                    .ThenInclude(h => h.Counter)
                .FirstOrDefaultAsync(t => t.Id == ticketId)
                ?? throw new NotFoundException("Không tìm thấy số thứ tự");

            ticket.EnsureNotPendingTransfer();

            // Kiểm tra trạng thái của số thứ tự
            if (ticket.Status is not (TicketStatus.Waiting or TicketStatus.InProgress))
                throw new BadRequestException("Số này đã kết thúc, không thể gọi");

            // Kiểm tra xem quầy có phục vụ dịch vụ của số thứ tự không
            var canServe = await _db.Counters.AnyAsync(c =>
                c.Code == counter.Code && c.Services.Any(s => s.Code == ticket.ServiceCode));

            if (!canServe)
                throw new BadRequestException("Quầy không phục vụ dịch vụ của số này");

            // Kiểm tra xem quầy có đang phục vụ số thứ tự khác hay không
            var busyNumber = await _db.TicketHandlings
                .Where(h => h.CounterCode == counter.Code
                         && h.EndedAt == null
                         && h.TicketId != ticketId
                         && (h.Status == HandlingStatus.Called || h.Status == HandlingStatus.Serving))
                .Select(h => h.Ticket.Number)
                .FirstOrDefaultAsync();

            if (busyNumber != null)
                throw new ConflictException(
                    $"Quầy đang xử lý số {busyNumber}, vui lòng hoàn thành hoặc bỏ qua trước khi gọi số khác");

            var now = DateTimeOffset.UtcNow;

            // Kiểm tra xem ticket vừa tìm được có được phân quầy hay chưa
            var handling = ticket.TicketHandlings.FirstOrDefault();

            if (handling == null)
            {
                // Số chưa phân quầy: quầy đang ngưng nhận số thì không lấy thêm
                if (counter.OperatingStatus == CounterOperatingStatus.Paused)
                    throw new BadRequestException("Quầy đang ngưng nhận số, chỉ gọi được số đã phân cho quầy");

                // Chưa phân quầy: phân luôn cho quầy đang gọi
                handling = new TicketHandling
                {
                    Status = HandlingStatus.Called,
                    CallCount = 1,
                    CalledAt = now,
                    LastCalledAt = now,
                    CounterCode = counter.Code,
                    Counter = counter,
                    CounterSessionId = session.Id
                };
                ticket.TicketHandlings.Add(handling);
            }
            else
            {
                if (handling.CounterCode != counter.Code)
                    throw new ConflictException($"Số này đang thuộc {handling.Counter.Name}");

                switch (handling.Status)
                {
                    case HandlingStatus.Assigned:
                        handling.Status = HandlingStatus.Called;
                        handling.CallCount = 1;
                        handling.CalledAt = now;
                        break;

                    case HandlingStatus.Called:
                        handling.CallCount++;
                        break;

                    default:
                        throw new BadRequestException("Số đang được phục vụ, không thể gọi");
                }

                handling.LastCalledAt = now;
                handling.CounterSessionId = session.Id;
            }

            ticket.Status = TicketStatus.InProgress;

            // Tạo âm thanh trước khi lưu: lỗi âm thanh thì không lưu lượt gọi
            var sound = GetCallSound(ticket.Number, counter.Code);

            await _db.SaveChangesSafeAsync();

            var response = _mapper.Map<CallTicketResponse>(handling);
            response.SoundUrl = $"data:audio/wav;base64,{sound}";
            return response;
        }

        // ======= Gọi số tiếp theo ======

        public async Task<CallTicketResponse> CallNextAsync(int accountId)
        {
            var session = await _db.CounterSessions
                .Where(s => s.AccountId == accountId && s.EndedAt == null)
                .Select(s => new { s.CounterCode, s.Counter.OperatingStatus })
                .FirstOrDefaultAsync()
                ?? throw new BadRequestException("Bạn chưa truy cập quầy nào, vui lòng mở phiên làm việc trước");

            var counterCode = session.CounterCode;

            // Quầy ngưng nhận số thì không lấy thêm số từ hàng chờ chung
            var canTakeNew = session.OperatingStatus == CounterOperatingStatus.Processing;

            // Dịch vụ quầy này phục vụ
            var serviceCodes = await _db.Counters
                .Where(c => c.Code == counterCode)
                .SelectMany(c => c.Services)
                .Select(s => s.Code)
                .ToListAsync();

            var todayStart = TimeHelper.TodayStart();

            var ticketId = await _db.Tickets
                .Where(t => t.Status == TicketStatus.Waiting && t.IssuedAt >= todayStart)
                .Where(t =>
                    // Đã phân cho quầy này, chưa gọi
                    t.TicketHandlings.Any(h => h.EndedAt == null
                                            && h.Status == HandlingStatus.Assigned
                                            && h.CounterCode == counterCode)
                    // Hoặc chưa phân quầy và thuộc dịch vụ quầy phục vụ (chỉ khi quầy đang nhận số)
                    || (canTakeNew
                        && !t.TicketHandlings.Any(h => h.EndedAt == null)
                        && serviceCodes.Contains(t.ServiceCode)))
                .OrderByDescending(t => t.IsPriority)   // số ưu tiên trước
                .ThenBy(t => t.IssuedAt)                // cùng loại thì ai cấp trước gọi trước
                .ThenBy(t => t.Id)
                .Select(t => (long?)t.Id)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Hiện không có số nào đang chờ");

            return await CallAsync(accountId, ticketId);
        }

        // Hoàn thành số thứ tự
        public async Task<TicketFinishResponse> CompleteAsync(int accountId)
        {
            var (_, handling) = await GetCurrentHandlingAsync(accountId);
            var now = DateTimeOffset.UtcNow;

            handling.Ticket.EnsureNotPendingTransfer();

            EnsureStarted(handling, now);
            handling.Status = HandlingStatus.Completed;
            handling.EndedAt = now;

            handling.Ticket.Status = TicketStatus.Completed;
            handling.Ticket.CompletedAt = now;

            await _db.SaveChangesSafeAsync();

            return _mapper.Map<TicketFinishResponse>(handling);
        }

        // Bỏ qua số 
        public async Task<TicketFinishResponse> SkipAsync(int accountId)
        {
            var (_, handling) = await GetCurrentHandlingAsync(accountId);

            // Chỉ bỏ qua khi đã gọi mà khách chưa đến
            if (handling.Status != HandlingStatus.Called)
                throw new BadRequestException("Số đang được phục vụ, không thể bỏ qua");

            handling.Ticket.EnsureNotPendingTransfer();


            var now = DateTimeOffset.UtcNow;

            handling.Status = HandlingStatus.Skipped;
            handling.EndedAt = now;

            handling.Ticket.Status = TicketStatus.Skipped;
            handling.Ticket.ReasonCancelled = "Khách vắng mặt khi được gọi";
            handling.Ticket.CompletedAt = now;

            await _db.SaveChangesSafeAsync();

            return _mapper.Map<TicketFinishResponse>(handling);
        }

        // Gọi lại số thứ tự
        public async Task<CallTicketResponse> RecallAsync(int accountId, string code)
        {
            var (session, handling) = await GetCurrentHandlingAsync(accountId);

            if (!string.Equals(handling.Ticket.Number, code.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new BadRequestException(
                    $"Số {code} không phải số đang xử lý của quầy, số hiện tại là {handling.Ticket.Number}");

            if (handling.Status != HandlingStatus.Called)
                throw new BadRequestException("Số đang được phục vụ, không thể gọi lại");

            handling.CallCount++;
            handling.LastCalledAt = DateTimeOffset.UtcNow;
            handling.CounterSessionId = session.Id;

            // Tạo âm thanh trước khi lưu: lỗi âm thanh thì không lưu lượt gọi
            var sound = GetCallSound(handling.Ticket.Number, handling.CounterCode);

            await _db.SaveChangesSafeAsync();

            var response = _mapper.Map<CallTicketResponse>(handling);
            response.SoundUrl = $"data:audio/wav;base64,{sound}";
            return response;
        }


        public async Task<SetTicketPriorityResponse> SetPriorityAsync(string unitCode, long ticketId)
        {
            // Chỉ tìm trong đơn vị của tài khoản
            var ticket = await _db.Tickets
                .FirstOrDefaultAsync(t => t.Id == ticketId && t.Service.UnitCode == unitCode)
                ?? throw new NotFoundException("Không tìm thấy số thứ tự");

            if (ticket.Status != TicketStatus.Waiting)
                throw new BadRequestException("Chỉ đặt ưu tiên được cho số đang chờ");

            ticket.EnsureNotPendingTransfer();


            // Đã là số ưu tiên thì không cần lưu lại
            if (!ticket.IsPriority)
            {
                ticket.IsPriority = true;
                await _db.SaveChangesSafeAsync();
            }

            return _mapper.Map<SetTicketPriorityResponse>(ticket);
        }





        // ===== Hàm phụ =====

        // Dùng chung cho danh sách và xuất file để hai nơi luôn cùng bộ lọc
        private IQueryable<Ticket> BuildQuery(TicketFilter filter, string unitCode)
        {
            if (filter.IssuedFrom.HasValue && filter.IssuedTo.HasValue
                && filter.IssuedFrom > filter.IssuedTo)
            {
                throw new BadRequestException("Thời gian bắt đầu không được lớn hơn thời gian kết thúc");
            }

            var query = _db.Tickets
                .AsNoTracking()
                .Where(t => t.Service.UnitCode == unitCode);

            if (filter.IsPriority.HasValue)
                query = query.Where(t => t.IsPriority == filter.IsPriority.Value);


            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();
                query = query.Where(t => t.Number.ToLower().Contains(keyword));
            }

            if (!string.IsNullOrWhiteSpace(filter.ServiceCode))
            {
                query = query.Where(t => t.ServiceCode == filter.ServiceCode);
            }

            if (!string.IsNullOrWhiteSpace(filter.CounterCode))
            {
                query = query.Where(t => t.TicketHandlings.Any(h => h.CounterCode == filter.CounterCode));
            }

            if (filter.Status.HasValue)
            {
                query = query.Where(t => t.Status == filter.Status.Value);
            }

            if (filter.IssuedFrom.HasValue)
            {
                var from = filter.IssuedFrom.Value.ToUtc();
                query = query.Where(t => t.IssuedAt >= from);
            }

            if (filter.IssuedTo.HasValue)
            {
                var to = filter.IssuedTo.Value.ToUtc();
                query = query.Where(t => t.IssuedAt <= to);
            }

            return query;
        }


        private static string StatusText(TicketStatus status)
        {
            return status switch
            {
                TicketStatus.Waiting => "Đang chờ",
                TicketStatus.InProgress => "Đang xử lý",
                TicketStatus.Completed => "Hoàn tất",
                TicketStatus.Skipped => "Bỏ qua",
                TicketStatus.Cancelled => "Đã hủy",
                _ => status.ToString()
            };
        }

        // Cache lại nội dung file đã ghép
        private string GetCallSound(string ticketNumber, string counterCode)
        {
            return _cache.GetOrCreate(CallSoundHelper.CacheKey(ticketNumber, counterCode), entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return CallSoundHelper.BuildBase64(_audioFolder, ticketNumber, counterCode);
            })!;
        }

        // Số chưa có thời điểm bắt đầu phục vụ thì lấy thời điểm gọi số làm thời điểm bắt đầu
        private static void EnsureStarted(TicketHandling handling, DateTimeOffset now)
        {
            // Đã có thời điểm bắt đầu thì giữ nguyên
            if (handling.StartedAt != null)
                return;

            if (handling.LastCalledAt != null)
                handling.StartedAt = handling.LastCalledAt;   // lần gọi gần nhất
            else if (handling.CalledAt != null)
                handling.StartedAt = handling.CalledAt;       // lần gọi đầu tiên
            else
                handling.StartedAt = now;                     // chưa từng gọi (hiếm gặp)
        }

        // Số đang gọi hoặc đang phục vụ của quầy mà tài khoản đang ngồi
        private async Task<(CounterSession Session, TicketHandling Handling)> GetCurrentHandlingAsync(int accountId)
        {
            var session = await _db.CounterSessions
                .Include(s => s.Counter)
                .FirstOrDefaultAsync(s => s.AccountId == accountId && s.EndedAt == null)
                ?? throw new BadRequestException("Bạn chưa truy cập quầy nào, vui lòng mở phiên làm việc trước");

            var handling = await _db.TicketHandlings
                .Include(h => h.Ticket)
                .Include(h => h.Counter)
                .FirstOrDefaultAsync(h => h.CounterCode == session.CounterCode
                                       && h.EndedAt == null
                                       && (h.Status == HandlingStatus.Called || h.Status == HandlingStatus.Serving))
                ?? throw new BadRequestException("Quầy hiện không có số nào đang gọi hoặc đang phục vụ");

            return (session, handling);
        }

        
    }
}