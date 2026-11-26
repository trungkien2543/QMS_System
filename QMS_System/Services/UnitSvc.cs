using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.ViewModels.Unit;

namespace QMS_System.Services
{
    public class UnitSvc : IUnitSvc
    {
        private readonly MyDBContext _context;
        private readonly IMapper _mapper;

        public UnitSvc(MyDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<List<GetUnitResponse>> GetAllAsync()
        {
            var units = await _context.Units
                .AsNoTracking()
                .OrderBy(u => u.Code)
                .ToListAsync();

            return _mapper.Map<List<GetUnitResponse>>(units);
        }

        public async Task<GetUnitResponse> GetByCodeAsync(string code)
        {
            var unit = await _context.Units
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Code == code)
                ?? throw new NotFoundException("Không tìm thấy đơn vị");

            return _mapper.Map<GetUnitResponse>(unit);
        }

        public async Task<GetUnitResponse> CreateAsync(CreateUnitRequest model)
        {
            var unit = _mapper.Map<Unit>(model);

            _context.Units.Add(unit);
            await _context.SaveChangesSafeAsync();

            return _mapper.Map<GetUnitResponse>(unit);
        }

        public async Task<GetUnitResponse> UpdateAsync(string code, UpdateUnitRequest model)
        {
            var unit = await _context.Units.FirstOrDefaultAsync(u => u.Code == code)
                ?? throw new NotFoundException("Không tìm thấy đơn vị");

            // Trường nào có gửi lên thì không được để trống / toàn khoảng trắng
            EnsureNotBlank(model.Name, "Tên đơn vị");
            EnsureNotBlank(model.DisplayName, "Tên hiển thị");
            EnsureNotBlank(model.Slogan, "Slogan");
            EnsureNotBlank(model.Phone, "Số điện thoại");
            EnsureNotBlank(model.Email, "Email");
            EnsureNotBlank(model.Website, "Website");

            var hasChange = model.Name != null || model.DisplayName != null || model.Slogan != null
                || model.Phone != null || model.Email != null || model.Website != null
                || model.Status != null;

            if (!hasChange)
                throw new BadRequestException("Không có thông tin nào để cập nhật");

            // AutoMapper chỉ ghi đè các trường khác null
            _mapper.Map(model, unit);

            await _context.SaveChangesSafeAsync();

            return _mapper.Map<GetUnitResponse>(unit);
        }

        private static void EnsureNotBlank(string? value, string fieldName)
        {
            if (value != null && string.IsNullOrWhiteSpace(value))
                throw new BadRequestException($"{fieldName} không được để trống");
        }

        public async Task DeleteAsync(string code)
        {
            var unit = await _context.Units.FirstOrDefaultAsync(u => u.Code == code)
                ?? throw new NotFoundException("Không tìm thấy đơn vị");

            var hasRelatedData =
                await _context.Accounts.AnyAsync(x => x.UnitCode == code) ||
                await _context.Services.AnyAsync(x => x.UnitCode == code) ||
                await _context.Devices.AnyAsync(x => x.UnitCode == code) ||
                await _context.Counters.AnyAsync(x => x.UnitCode == code) ||
                await _context.News.AnyAsync(x => x.UnitCode == code);

            if (hasRelatedData)
                throw new ConflictException("Đơn vị đang có dữ liệu liên quan, không thể xóa. Hãy chuyển sang trạng thái không hoạt động");

            _context.Units.Remove(unit);
            await _context.SaveChangesSafeAsync();
        }
    }
}
