using AutoMapper;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Service;
using QMS_System.ViewModels;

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
    }
}
