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
            _audioFolder = Path.Combine(env.ContentRootPath, "QMS_Voice");
        }

        // ===== Danh sách =====

        public async Task<PagedResponse<TicketResponse>> GetListAsync(
            PagingRequest paging, TicketFilter filter, string unitCode)
        {
            var query = BuildQuery(filter, unitCode);

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderByDescending(t => t.IssuedAt)
                .ThenByDescending(t => t.Id)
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
                sheet.Cell(r, 4).Value = FormatTime(t.IssuedAt);
                sheet.Cell(r, 5).Value = FormatTime(t.StartedAt);
                sheet.Cell(r, 6).Value = FormatTime(t.CompletedAt);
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
            if (!WorkingTime.IsWithinWorkingHours(DateTimeOffset.UtcNow))
            {
                throw new BadRequestException("Hiện đã ngoài giờ làm việc (08:00 - 17:00), không thể cấp số");
            }

            // 3-4. Trong giờ: phải có ít nhất 1 quầy đang làm việc phục vụ dịch vụ này.
            // Chọn quầy trước khi cấp số để không bị hụt số khi không có quầy phù hợp.
            var counterCode = await _counterSvc.FindBestCounterAsync(service.Code, unitCode)
                ?? throw new BadRequestException("Hiện không có quầy nào đang làm việc để phục vụ dịch vụ này");

            // 5. Hợp lệ: cấp số
            var number = await _numberingSvc.GenerateNumberAsync(service.Code);

            var ticket = new Ticket
            {
                Number = number,
                Status = TicketStatus.Waiting,
                ServiceCode = service.Code,
                IssuedAt = DateTimeOffset.UtcNow,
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

            return await _db.Tickets
                .AsNoTracking()
                .Where(t => t.Id == ticket.Id)
                .ProjectTo<TicketResponse>(_mapper.ConfigurationProvider)
                .FirstAsync();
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

            if (counter.OperatingStatus != CounterOperatingStatus.Processing)
                throw new BadRequestException("Quầy chưa mở, vui lòng mở quầy trước khi gọi số");

            // Tìm số thứ tự 
            var ticket = await _db.Tickets
                .Include(t => t.TicketHandlings.Where(h => h.EndedAt == null))
                    .ThenInclude(h => h.Counter)
                .FirstOrDefaultAsync(t => t.Id == ticketId)
                ?? throw new NotFoundException("Không tìm thấy số thứ tự");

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
                var from = filter.IssuedFrom.Value.ToUtcOffset();
                query = query.Where(t => t.IssuedAt >= from);
            }

            if (filter.IssuedTo.HasValue)
            {
                var to = filter.IssuedTo.Value.ToUtcOffset();
                query = query.Where(t => t.IssuedAt <= to);
            }

            return query;
        }

        // Hiển thị theo giờ Việt Nam
        private static string FormatTime(DateTimeOffset? value)
        {
            return value.HasValue
                ? value.Value.ToOffset(WorkingTime.VnOffset).ToString("dd/MM/yyyy HH:mm:ss")
                : "";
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
    }
}