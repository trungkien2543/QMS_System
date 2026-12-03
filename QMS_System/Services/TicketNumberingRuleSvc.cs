using AutoMapper;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.TicketNumberRule;
using QMS_System.ViewModels;
using AutoMapper.QueryableExtensions;

namespace QMS_System.Services
{
    public class TicketNumberingRuleSvc : ITicketNumberingRuleSvc
    {
        private static readonly TimeSpan _vnOffset = TimeSpan.FromHours(7);

        private readonly MyDBContext _db;
        private readonly IMapper _mapper;

        public TicketNumberingRuleSvc(MyDBContext db, IMapper mapper)
        {
            _db = db;
            _mapper = mapper;
        }

        // ===== Danh sách / chi tiết =====

        public async Task<PagedResponse<TicketNumberingRuleResponse>> GetListAsync(
            PagingRequest paging, TicketNumberingRuleFilter filter, string unitCode)
        {
            var query = InUnit(unitCode).AsNoTracking();

            if (filter.Scope.HasValue)
            {
                query = query.Where(r => r.Scope == filter.Scope.Value);
            }

            if (filter.CodeSource.HasValue)
            {
                query = query.Where(r => r.CodeSource == filter.CodeSource.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();

                query = query.Where(r =>
                    (r.ManualCode != null && r.ManualCode.ToLower().Contains(keyword))
                    || (r.ServiceCode != null && r.ServiceCode.ToLower().Contains(keyword))
                    || (r.Service != null && r.Service.Name.ToLower().Contains(keyword)));
            }

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderBy(r => r.Scope)
                .ThenBy(r => r.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<TicketNumberingRuleResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<TicketNumberingRuleResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<TicketNumberingRuleResponse> GetByIdAsync(int id, string unitCode)
        {
            return await InUnit(unitCode)
                .AsNoTracking()
                .Where(r => r.Id == id)
                .ProjectTo<TicketNumberingRuleResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy quy tắc cấp số");
        }

        // ===== Thêm / sửa / xóa =====

        public async Task<TicketNumberingRuleResponse> CreateAsync(
            CreateTicketNumberingRuleRequest request, string unitCode)
        {
            ValidateCodeInput(request.CodeSource, request.ManualCode);

            var rule = new TicketNumberingRule
            {
                Scope = request.Scope,
                CodeSource = request.CodeSource,
                ManualCode = NormalizeManualCode(request.CodeSource, request.ManualCode),
                CodePosition = request.CodePosition,
                StartNumber = request.StartNumber,
                CreatedAt = DateTimeOffset.UtcNow
            };

            if (request.Scope == NumberingScope.System)
            {
                if (!string.IsNullOrWhiteSpace(request.ServiceCode))
                {
                    throw new BadRequestException("Quy tắc chung không gắn với dịch vụ");
                }

                rule.UnitCode = unitCode;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(request.ServiceCode))
                {
                    throw new BadRequestException("Quy tắc riêng phải chọn dịch vụ");
                }

                var service = await _db.Services
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Code == request.ServiceCode && s.UnitCode == unitCode)
                    ?? throw new NotFoundException("Không tìm thấy dịch vụ");

                EnsureServiceCodeUsable(request.CodeSource, service.Code);
                rule.ServiceCode = service.Code;
            }

            _db.TicketNumberingRules.Add(rule);
            await _db.SaveChangesSafeAsync();

            return await GetByIdAsync(rule.Id, unitCode);
        }

        public async Task<TicketNumberingRuleResponse> UpdateAsync(
            int id, UpdateTicketNumberingRuleRequest request, string unitCode)
        {
            ValidateCodeInput(request.CodeSource, request.ManualCode);

            var rule = await FindTrackedAsync(id, unitCode);

            if (rule.Scope == NumberingScope.Service)
            {
                EnsureServiceCodeUsable(request.CodeSource, rule.ServiceCode!);
            }

            rule.CodeSource = request.CodeSource;
            rule.ManualCode = NormalizeManualCode(request.CodeSource, request.ManualCode);
            rule.CodePosition = request.CodePosition;
            rule.StartNumber = request.StartNumber;
            rule.UpdatedAt = DateTimeOffset.UtcNow;

            await _db.SaveChangesSafeAsync();

            return await GetByIdAsync(rule.Id, unitCode);
        }

        public async Task DeleteAsync(int id, string unitCode)
        {
            var rule = await FindTrackedAsync(id, unitCode);

            // Quy tắc chung phải luôn tồn tại để dịch vụ không có quy tắc riêng vẫn cấp được số
            if (rule.Scope == NumberingScope.System)
            {
                throw new BadRequestException("Không thể xóa quy tắc chung của đơn vị, chỉ có thể chỉnh sửa");
            }

            _db.TicketNumberingRules.Remove(rule);   // bộ đếm xóa theo (cascade)
            await _db.SaveChangesSafeAsync();
        }

        // ===== Xem thử =====

        // Chỉ nhận mã dịch vụ, trả về số kế tiếp sẽ được cấp. Chỉ đọc bộ đếm, không tăng số
        public async Task<PreviewTicketNumberingResponse> PreviewAsync(string serviceCode)
        {
            var service = await _db.Services
                .AsNoTracking()
                .Include(s => s.NumberingRule)
                .FirstOrDefaultAsync(s => s.Code == serviceCode)
                ?? throw new NotFoundException("Không tìm thấy dịch vụ");

            var rule = await FindRuleAsync(service);

            var today = TodayVn();

            var last = await _db.TicketSequences
                .AsNoTracking()
                .Where(s => s.RuleId == rule.Id && s.Date == today)
                .Select(s => (int?)s.LastNumber)
                .FirstOrDefaultAsync();

            var next = last.HasValue ? last.Value + 1 : rule.StartNumber;

            var code = TicketNumberFormatter.ResolveCode(rule.CodeSource, rule.ManualCode, service.Code);

            return new PreviewTicketNumberingResponse
            {
                ServiceCode = service.Code,
                Scope = rule.Scope,
                Number = TicketNumberFormatter.Format(code, next, rule.CodePosition)
            };
        }

        // ===== Cấp số cho vé =====

        public async Task<string> GenerateNumberAsync(string serviceCode)
        {
            var service = await _db.Services
                .Include(s => s.NumberingRule)
                .FirstOrDefaultAsync(s => s.Code == serviceCode)
                ?? throw new NotFoundException("Không tìm thấy dịch vụ");

            var rule = await FindRuleAsync(service);

            var code = TicketNumberFormatter.ResolveCode(rule.CodeSource, rule.ManualCode, service.Code);

            var last = await NextNumberAsync(rule.Id, TodayVn(), rule.StartNumber);

            return TicketNumberFormatter.Format(code, last, rule.CodePosition);
        }

        // ===== Hàm phụ =====

        // Quy tắc thuộc đơn vị: chung gắn Unit, riêng gắn Service (đơn vị suy ra từ Service)
        private IQueryable<TicketNumberingRule> InUnit(string unitCode)
        {
            return _db.TicketNumberingRules.Where(r =>
                r.UnitCode == unitCode
                || (r.Service != null && r.Service.UnitCode == unitCode));
        }

        // Quy tắc riêng của dịch vụ, không có thì dùng quy tắc chung của đơn vị
        // (service phải được Include NumberingRule trước khi gọi)
        private async Task<TicketNumberingRule> FindRuleAsync(Service service)
        {
            // Dịch vụ có quy tắc riêng thì dùng luôn
            if (service.NumberingRule != null)
            {
                return service.NumberingRule;
            }

            // Không có thì dùng quy tắc chung của đơn vị chứa dịch vụ
            var systemRule = await _db.TicketNumberingRules
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.UnitCode == service.UnitCode);

            if (systemRule == null)
            {
                throw new BadRequestException("Chưa cấu hình quy tắc cấp số");
            }

            return systemRule;
        }

        private async Task<TicketNumberingRule> FindTrackedAsync(int id, string unitCode)
        {
            var rule = await InUnit(unitCode).FirstOrDefaultAsync(r => r.Id == id);

            if (rule == null)
            {
                throw new NotFoundException("Không tìm thấy quy tắc cấp số");
            }

            return rule;
        }

        // Kiểm tra logic việc chọn loại quy tắc của người dùng
        private static void ValidateCodeInput(NumberingCodeSource source, string? manualCode)
        {
            if (source == NumberingCodeSource.Manual && string.IsNullOrWhiteSpace(manualCode))
            {
                throw new BadRequestException("Vui lòng nhập mã khi chọn mã nhập tay");
            }

            if (source == NumberingCodeSource.ServiceCode && !string.IsNullOrWhiteSpace(manualCode))
            {
                throw new BadRequestException("Không nhập mã tay khi dùng mã dịch vụ");
            }
        }

        // Chuẩn hóa manual code
        private static string? NormalizeManualCode(NumberingCodeSource source, string? manualCode)
        {
            if (source == NumberingCodeSource.Manual)
            {
                return manualCode!.Trim();
            }

            return null;
        }

        // Kiểm tra xem mã dịch vụ có đủ 3 ký tự để làm mã số cho stt không
        private static void EnsureServiceCodeUsable(NumberingCodeSource source, string serviceCode)
        {
            if (source == NumberingCodeSource.ServiceCode
                && serviceCode.Trim().Length < TicketNumberFormatter.CodeLength)
            {
                throw new BadRequestException(
                    $"Mã dịch vụ phải có tối thiểu {TicketNumberFormatter.CodeLength} ký tự để dùng làm mã cấp số");
            }
        }

        // Hàm trả về ngày hiện tại của Việt Nam so với UTC0 để tiến hành bốc số cho đúng
        // Vì nếu dùng UTC 0 thì sẽ đến lúc ở Việt Nam đang trong h làm việc mà UTC qua ngày mới là hệ thống reset số lại
        private static DateTimeOffset TodayVn()
        {
            var now = DateTimeOffset.UtcNow.ToOffset(_vnOffset);
            return new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, _vnOffset)
                .ToUtcOffset();
        }

        // Upsert: chưa có dòng của (quy tắc, ngày) thì thêm với StartNumber, có rồi thì tăng 1
        private async Task<int> NextNumberAsync(int ruleId, DateTimeOffset date, int startNumber)
        {
            var rows = await _db.Database.SqlQuery<int>($@"
                INSERT INTO ""TicketSequences"" (""RuleId"", ""Date"", ""LastNumber"")
                VALUES ({ruleId}, {date}, {startNumber})
                ON CONFLICT (""RuleId"", ""Date"")
                DO UPDATE SET ""LastNumber"" = ""TicketSequences"".""LastNumber"" + 1
                RETURNING ""LastNumber"" AS ""Value""").ToListAsync();

            return rows.Single();
        }
    }
}
