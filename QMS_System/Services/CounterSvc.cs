using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Counter;
using QMS_System.ViewModels;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using QMS_System.Helpers;

namespace QMS_System.Services
{
    public class CounterSvc : ICounterSvc
    {
        private readonly MyDBContext _context;
        private readonly IMapper _mapper;


        public CounterSvc(MyDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<CounterListResponse> CreateCounterAsync(CounterCreateRequest request, string unitCode)
        {
            // Kiểm tra mã quầy đã tồn tại trong hệ thống
            bool codeExists = await _context.Counters
                .AnyAsync(c => c.Code == request.Code);

            if (codeExists)
                throw new ConflictException("Mã quầy đã tồn tại");

            // Kiểm tra trạng thái quầy
            if (!Enum.IsDefined(request.Status))
                throw new BadRequestException("Trạng thái quầy không hợp lệ");

            // Chuẩn hóa danh sách mã dịch vụ
            var serviceCodes = request.ServiceCodes
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Select(code => code.Trim())
                .Distinct()
                .ToList();

            // Lấy các dịch vụ thuộc đơn vị đang đăng nhập
            var services = await _context.Services
                .Where(s =>
                    serviceCodes.Contains(s.Code) &&
                    s.UnitCode == unitCode)
                .ToListAsync();

            // Đảm bảo tất cả dịch vụ được chọn đều hợp lệ
            if (services.Count != serviceCodes.Count)
            {
                throw new BadRequestException(
                    "Một hoặc nhiều dịch vụ không tồn tại hoặc không thuộc đơn vị của bạn");
            }

            var counter = _mapper.Map<Counter>(request);

            counter.UnitCode = unitCode;
            counter.OperatingStatus = CounterOperatingStatus.Offline;
            counter.Services = services;

            _context.Counters.Add(counter);

            await _context.SaveChangesAsync();

            return _mapper.Map<CounterListResponse>(counter);
        }

        public async Task<List<CounterProcessingResponse>> GetCounterProcessingTime(string unitCode, CounterProcessingRequest request)
        {
            if (request.From > request.To)
                throw new BadRequestException("Ngày bắt đầu không được lớn hơn ngày kết thúc");


            var query = _context.TicketHandlings
                .AsNoTracking()
                .Where(h => h.Ticket.Service.UnitCode == unitCode
                         && h.Status == HandlingStatus.Completed
                         && h.StartedAt != null
                         && h.EndedAt != null);

            if (request.From.HasValue)
            {
                var from = TimeHelper.ToUtc(request.From.Value.Date);
                query = query.Where(h => h.StartedAt >= from);
            }

            if (request.To.HasValue)
            {
                var to = TimeHelper.ToUtc(request.To.Value.Date.AddDays(1));
                query = query.Where(h => h.StartedAt < to);
            }

            var handlings = await query
                .Select(h => new { h.CounterCode, h.StartedAt, h.EndedAt })
                .ToListAsync();

            return handlings
                .GroupBy(h => h.CounterCode)
                .Select(g => new CounterProcessingResponse
                {
                    CounterCode = g.Key,
                    TotalCompleted = g.Count(),
                    AverageProcessingMinutes = Math.Round(
                        g.Average(h => (h.EndedAt!.Value - h.StartedAt!.Value).TotalMinutes), 2)
                })
                .OrderBy(x => x.CounterCode)
                .ToList();
        }

        public async Task<CounterDetailResponse> GetCounterDetailAsync(string code, string unitCode)
        {
            var detail = await _context.Counters
                .AsNoTracking()
                .Where(c => c.Code == code && c.UnitCode == unitCode)
                .ProjectTo<CounterDetailResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();

            if (detail == null)
                throw new NotFoundException("Không tìm thấy quầy");

            return detail;
        }

        public async Task<PagedResponse<CounterListResponse>> GetCountersAsync(CounterListRequest request, string unitCode)
        {
            // Base query
            IQueryable<Counter> query = _context.Counters
                                        .AsNoTracking()
                                        .Where(c => c.UnitCode == unitCode);

            // Search by Code or Name
            if (!string.IsNullOrWhiteSpace(request.Keyword))
            {
                string keyword = request.Keyword.Trim();

                query = query.Where(c =>
                    c.Code.Contains(keyword) ||
                    c.Name.Contains(keyword));
            }

            // Filter by Status
            if (request.Status.HasValue)
            {
                if (!Enum.IsDefined(typeof(CounterStatus), request.Status.Value))
                {
                    throw new BadRequestException("Trạng thái quầy không hợp lệ");
                }

                query = query.Where(c => c.Status == request.Status.Value);
            }

            var operatingStatus = request.OperatingStatus;

            Console.WriteLine("KKien" + operatingStatus);

            // Filter by OperatingStatus
            if (request.OperatingStatus.HasValue)
            {
                if (!Enum.IsDefined(
                    typeof(CounterOperatingStatus),
                    request.OperatingStatus.Value))
                {
                    throw new BadRequestException("Trạng thái hoạt động không hợp lệ");
                }

                query = query.Where(c =>
                    c.OperatingStatus == request.OperatingStatus.Value);
            }

            // Total records after filtering
            int totalItems = await query.CountAsync();

            // Pagination
            var items = await query
                .OrderBy(c => c.Code)
                .Skip(request.Skip)
                .Take(request.PageSize)
                .ProjectTo<CounterListResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<CounterListResponse>
            {
                Items = items,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<CounterListResponse> UpdateCounterAsync(string code, CounterUpdateRequest request, string unitCode)
        {
            var counter = await _context.Counters
                .Include(c => c.Services)
                .FirstOrDefaultAsync(c => c.Code == code && c.UnitCode == unitCode);

            if (counter == null)
                throw new NotFoundException("Không tìm thấy quầy");

            // Name
            if (request.Name != null)
            {
                if (string.IsNullOrWhiteSpace(request.Name))
                    throw new BadRequestException("Tên quầy không được để trống");

                counter.Name = request.Name.Trim();
            }

            // Description: gửi "" thì xóa mô tả
            if (request.Description != null)
            {
                counter.Description = string.IsNullOrWhiteSpace(request.Description)
                    ? null
                    : request.Description.Trim();
            }

            // Status
            if (request.Status.HasValue)
            {
                if (!Enum.IsDefined(request.Status.Value))
                    throw new BadRequestException("Trạng thái quầy không hợp lệ");

                // Không cho ngưng quầy đang xử lý
                if (request.Status == CounterStatus.Inactive &&
                    counter.OperatingStatus == CounterOperatingStatus.Processing)
                    throw new ConflictException("Quầy đang xử lý, không thể ngưng hoạt động");

                counter.Status = request.Status.Value;
            }

            // Services: null giữ nguyên, [] bỏ hết, [...] thay bằng danh sách mới
            if (request.ServiceCodes != null)
            {
                var serviceCodes = request.ServiceCodes
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Select(c => c.Trim())
                    .Distinct()
                    .ToList();

                var services = await _context.Services
                    .Where(s => serviceCodes.Contains(s.Code) && s.UnitCode == unitCode)
                    .ToListAsync();

                if (services.Count != serviceCodes.Count)
                    throw new BadRequestException(
                        "Một hoặc nhiều dịch vụ không tồn tại hoặc không thuộc đơn vị của bạn");

                // Bỏ dịch vụ không còn trong danh sách mới
                var toRemove = counter.Services
                    .Where(s => !serviceCodes.Contains(s.Code))
                    .ToList();

                foreach (var s in toRemove)
                    counter.Services.Remove(s);

                // Thêm dịch vụ mới
                foreach (var s in services)
                {
                    if (!counter.Services.Any(x => x.Code == s.Code))
                        counter.Services.Add(s);
                }
            }

            await _context.SaveChangesSafeAsync();

            return _mapper.Map<CounterListResponse>(counter);
        }

        public async Task<PagedResponse<CounterTicketResponse>> GetCounterTicketsAsync(string code, PagingRequest request, string unitCode)
        {
            // Quầy phải thuộc đơn vị đang đăng nhập
            bool exists = await _context.Counters
                .AnyAsync(c => c.Code == code && c.UnitCode == unitCode);

            if (!exists)
                throw new NotFoundException("Không tìm thấy quầy");

            // Các stt đã xử lý xong tại quầy này
            IQueryable<TicketHandling> query = _context.TicketHandlings
                .AsNoTracking()
                .Where(h => h.CounterCode == code && h.Status == HandlingStatus.Completed);

            int totalItems = await query.CountAsync();

            // Thêm Id để thứ tự ổn định khi nhiều dòng có cùng EndedAt
            var items = await query
                .OrderByDescending(h => h.EndedAt)
                .ThenByDescending(h => h.Id)
                .Skip(request.Skip)
                .Take(request.PageSize)
                .ProjectTo<CounterTicketResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<CounterTicketResponse>
            {
                Items = items,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<string?> FindBestCounterAsync(string serviceCode, string unitCode, string? excludeCounterCode = null)
        {
            var todayStart = TimeHelper.TodayStartUtc();

            // Bước 1: lấy các quầy đủ điều kiện nhận số
            var counterCodes = await _context.Counters
                .AsNoTracking()
                .Where(c => c.UnitCode == unitCode
                            && c.Code != excludeCounterCode      // loại quầy hiện tại khi chuyển quầy
                            && c.Status == CounterStatus.Active
                            && c.OperatingStatus == CounterOperatingStatus.Processing
                            && c.Services.Any(s => s.Code == serviceCode)
                            && c.Sessions.Any(s => s.EndedAt == null))
                .Select(c => c.Code)
                .ToListAsync();

            if (counterCodes.Count == 0) return null;
            if (counterCodes.Count == 1) return counterCodes[0];

            // Bước 2: lấy số liệu của các quầy đó
            // Handling đang mở hoặc đã gọi trong hôm nay
            var handlings = await _context.TicketHandlings
                .AsNoTracking()
                .Where(h => counterCodes.Contains(h.CounterCode)
                            && (h.EndedAt == null || h.CalledAt >= todayStart))
                .Select(h => new
                {
                    h.CounterCode,
                    h.Status,
                    h.EndedAt,
                    h.CalledAt,
                    h.CounterSessionId
                })
                .ToListAsync();

            // Phiên đang mở của từng quầy (mỗi quầy tối đa 1 phiên mở)
            var sessions = await _context.CounterSessions
                .AsNoTracking()
                .Where(s => counterCodes.Contains(s.CounterCode) && s.EndedAt == null)
                .Select(s => new { s.Id, s.CounterCode, s.StartedAt })
                .ToDictionaryAsync(s => s.CounterCode);

            // Lần gần nhất quầy được giao số (Id lớn hơn = gần đây hơn)
            var lastAssigned = await _context.TicketHandlings
                .AsNoTracking()
                .Where(h => counterCodes.Contains(h.CounterCode))
                .GroupBy(h => h.CounterCode)
                .Select(g => new { CounterCode = g.Key, LastId = g.Max(h => h.Id) }) // Chỉ  lấy những lần xử lý mới nhất của quầy dựa vào id của ticket handling
                .ToDictionaryAsync(x => x.CounterCode, x => x.LastId);

            // Bước 3: tính điểm từng quầy rồi chọn theo thứ tự ưu tiên
            var best = counterCodes
                .Select(code =>
                {
                    var mine = handlings.Where(h => h.CounterCode == code).ToList();
                    sessions.TryGetValue(code, out var session);

                    return new
                    {
                        Code = code,

                        // 1. Số khách đang chờ quầy gọi
                        Waiting = mine.Count(h => h.EndedAt == null
                                                  && h.Status == HandlingStatus.Assigned),

                        // 2. Quầy đang bận (có số đang gọi hoặc đang phục vụ)
                        Busy = mine.Any(h => h.EndedAt == null
                                             && (h.Status == HandlingStatus.Called
                                                 || h.Status == HandlingStatus.Serving)),

                        // 3. Số lượt đã phục vụ trong ngày
                        ServedToday = mine.Count(h => h.CalledAt != null
                                                      && h.CalledAt >= todayStart),

                        // 4. Quầy mới mở: chưa xử lý khách nào trong phiên hiện tại
                        HandledInSession = session == null ? 0
                            : mine.Count(h => h.CounterSessionId == session.Id
                                              && h.CalledAt != null),
                        SessionStartedAt = session?.StartedAt ?? DateTimeOffset.MinValue,

                        // 5. Lâu chưa được giao số nhất (0 = chưa từng)
                        LastAssignedId = lastAssigned.GetValueOrDefault(code, 0)
                    };
                })
                .OrderBy(x => x.Waiting)                            // 1. ít khách chờ hơn
                .ThenBy(x => x.Busy)                                // 2. rảnh trước (false < true)
                .ThenBy(x => x.ServedToday)                         // 3. phục vụ ít lượt hơn
                .ThenBy(x => x.HandledInSession == 0 ? 0 : 1)       // 4. chưa xử lý khách nào
                .ThenByDescending(x => x.SessionStartedAt)          //    mở phiên gần đây hơn
                .ThenBy(x => x.LastAssignedId)                      // 5. lâu chưa được giao số
                .ThenBy(x => x.Code)
                .First();

            return best.Code;
        }
    }
}
