using AutoMapper;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Service;
using QMS_System.ViewModels;
using AutoMapper.QueryableExtensions;
using QMS_System.Helpers;

namespace QMS_System.Services
{
    public class ServiceSvc : IServiceSvc
    {
        private readonly MyDBContext _context;
        private readonly IMapper _mapper;

        public ServiceSvc(MyDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<PagedResponse<ServiceListResponse>> GetListAsync(int accountId, ServiceListRequest request)
        {
            // Chỉ lấy dịch vụ thuộc đơn vị của tài khoản đang đăng nhập
            var unitCode = await _context.Accounts
                .AsNoTracking()
                .Where(a => a.Id == accountId)
                .Select(a => a.UnitCode)
                .FirstOrDefaultAsync();

            if (unitCode == null)
                throw new UnauthorizedException("Tài khoản không tồn tại");

            var query = _context.Services
                .AsNoTracking()
                .Where(s => s.UnitCode == unitCode);

            if (request.Status.HasValue)
                query = query.Where(s => s.Status == request.Status.Value);

            if (!string.IsNullOrWhiteSpace(request.CounterCode))
            {
                var counterCode = request.CounterCode.Trim();
                query = query.Where(s => s.Counters.Any(c => c.Code == counterCode));
            }

            if (!string.IsNullOrWhiteSpace(request.Keyword))
            {
                var keyword = request.Keyword.Trim().ToLower();

                query = query.Where(s =>
                    s.Code.ToLower().Contains(keyword) ||
                    s.Name.ToLower().Contains(keyword));
            }

            var totalItems = await query.CountAsync();

            var services = await query
                .Include(s => s.Counters)
                .OrderBy(s => s.Code)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync();

            return new PagedResponse<ServiceListResponse>
            {
                Items = _mapper.Map<List<ServiceListResponse>>(services),
                Page = request.Page,
                PageSize = request.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<ServiceDetailResponse> GetDetailAsync(string code, ServiceTicketFilterRequest filter)
        {
            if (filter.IssuedFrom.HasValue && filter.IssuedTo.HasValue && filter.IssuedFrom > filter.IssuedTo)
                throw new BadRequestException("Thời gian cấp: ngày bắt đầu không được lớn hơn ngày kết thúc");

            if (filter.HandlingFrom.HasValue && filter.HandlingTo.HasValue && filter.HandlingFrom > filter.HandlingTo)
                throw new BadRequestException("Thời gian xử lý: ngày bắt đầu không được lớn hơn ngày kết thúc");

            var service = await _context.Services
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Code == code)
                ?? throw new NotFoundException("Không tìm thấy dịch vụ");

            var response = _mapper.Map<ServiceDetailResponse>(service);

            response.Counters = await _context.Counters
                .AsNoTracking()
                .Where(c => c.Services.Any(s => s.Code == code))
                .OrderBy(c => c.Code)
                .ProjectTo<ServiceCounterResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            response.Tickets = await GetTicketsAsync(code, filter);

            return response;
        }

        private async Task<PagedResponse<ServiceTicketResponse>> GetTicketsAsync(
            string code, ServiceTicketFilterRequest filter)
        {
            var page = Math.Max(filter.Page, 1);
            var pageSize = Math.Clamp(filter.PageSize, 1, 100);

            var query = _context.Tickets
                .AsNoTracking()
                .Where(t => t.ServiceCode == code);

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();

                query = query.Where(t =>
                    t.Number.ToLower().Contains(keyword) ||
                    t.TicketHandlings.Any(h =>
                        h.CounterCode.ToLower().Contains(keyword) ||
                        h.Counter.Name.ToLower().Contains(keyword) ||
                        (h.CounterSession != null &&
                         h.CounterSession.Account.FullName.ToLower().Contains(keyword))));
            }

            if (filter.Status.HasValue)
                query = query.Where(t => t.Status == filter.Status.Value);

            if (filter.IssuedFrom.HasValue)
            {
                var issuedFrom = filter.IssuedFrom.Value.ToUtcOffset();
                query = query.Where(t => t.IssuedAt >= issuedFrom);
            }

            if (filter.IssuedTo.HasValue)
            {
                var issuedTo = filter.IssuedTo.Value.ToUtcOffset();
                query = query.Where(t => t.IssuedAt <= issuedTo);
            }

            if (filter.HandlingFrom.HasValue)
            {
                var handlingFrom = filter.HandlingFrom.Value.ToUtcOffset();
                query = query.Where(t => t.TicketHandlings.Any(h =>
                    h.StartedAt != null && h.StartedAt >= handlingFrom));
            }

            if (filter.HandlingTo.HasValue)
            {
                var handlingTo = filter.HandlingTo.Value.ToUtcOffset();
                query = query.Where(t => t.TicketHandlings.Any(h =>
                    h.StartedAt != null && h.StartedAt <= handlingTo));
            }

            var total = await query.CountAsync();

            // Mỗi ticket lấy lần xử lý gần nhất (ticket có thể bị chuyển quầy)
            var items = await query
                .OrderByDescending(t => t.IssuedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new
                {
                    Ticket = t,
                    Handling = t.TicketHandlings.OrderByDescending(h => h.Id).FirstOrDefault()
                })
                .Select(x => new ServiceTicketResponse
                {
                    Id = x.Ticket.Id,
                    Number = x.Ticket.Number,
                    Status = x.Ticket.Status,
                    IssuedAt = x.Ticket.IssuedAt,
                    HandlingStatus = (HandlingStatus?)x.Handling.Status,
                    CounterCode = x.Handling.CounterCode,
                    CounterName = x.Handling.Counter.Name,
                    HandlerName = x.Handling.CounterSession.Account.FullName,
                    HandlingStartedAt = x.Handling.StartedAt,
                    HandlingEndedAt = x.Handling.EndedAt
                })
                .ToListAsync();

            return new PagedResponse<ServiceTicketResponse>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalItems = total
            };
        }

        public async Task<ServiceListResponse> CreateAsync(int accountId, ServiceCreateRequest request)
        {
            var unitCode = await GetUnitCodeAsync(accountId);

            var code = request.Code.Trim();
            if (await _context.Services.AnyAsync(s => s.Code == code))
                throw new ConflictException("Mã dịch vụ đã tồn tại");

            var service = _mapper.Map<Service>(request);
            service.Code = code;
            service.Name = request.Name.Trim();
            service.UnitCode = unitCode;

            if (request.ImageFile is not null)
                service.Image = await ImageHelper.ReadImageAsync(request.ImageFile, "Ảnh dịch vụ");

            _context.Services.Add(service);
            await _context.SaveChangesSafeAsync();

            return _mapper.Map<ServiceListResponse>(service);
        }

        public async Task<ServiceListResponse> UpdateAsync(int accountId, string code, ServiceUpdateRequest request)
        {
            var unitCode = await GetUnitCodeAsync(accountId);

            var service = await _context.Services
                .Include(s => s.Counters)
                .FirstOrDefaultAsync(s => s.Code == code)
                ?? throw new NotFoundException("Không tìm thấy dịch vụ");

            if (service.UnitCode != unitCode)
                throw new ForbiddenException("Bạn không có quyền sửa dịch vụ này");

            _mapper.Map(request, service);
            service.Name = request.Name.Trim();

            // Có gửi ảnh mới thì thay; RemoveImage thì xóa; không thì giữ ảnh cũ
            if (request.ImageFile is not null)
                service.Image = await ImageHelper.ReadImageAsync(request.ImageFile, "Ảnh dịch vụ");
            else if (request.RemoveImage)
                service.Image = null;


            await _context.SaveChangesSafeAsync();

            return _mapper.Map<ServiceListResponse>(service);
        }

        private async Task<string> GetUnitCodeAsync(int accountId)
        {
            var unitCode = await _context.Accounts
                .AsNoTracking()
                .Where(a => a.Id == accountId)
                .Select(a => a.UnitCode)
                .FirstOrDefaultAsync();

            return unitCode ?? throw new UnauthorizedException("Tài khoản không tồn tại");
        }

    }
}

