using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.FeedbackSetting;

namespace QMS_System.Services
{
    public class FeedbackSettingSvc : IFeedbackSettingSvc
    {
        private readonly MyDBContext _context;

        public FeedbackSettingSvc(MyDBContext context)
        {
            _context = context;
        }

        public async Task<FeedbackSettingResponse> GetAsync(string unitCode)
        {
            var response = await _context.FeedbackSettings
                .AsNoTracking()
                .Where(x => x.UnitCode == unitCode)
                .Select(x => new FeedbackSettingResponse
                {
                    TemplateCode = x.TemplateCode,
                    TemplateName = x.Template != null ? x.Template.Name : null,
                    UpdatedAt = x.UpdatedAt
                })
                .FirstOrDefaultAsync();

            // Đơn vị chưa chọn mẫu nào thì trả về response rỗng
            return response ?? new FeedbackSettingResponse();
        }

        public async Task<FeedbackSettingResponse> UpdateAsync(string unitCode, FeedbackSettingUpdateRequest request)
        {
            var exists = await _context.FeedbackTemplates
                .AnyAsync(x => x.UnitCode == unitCode && x.Code == request.TemplateCode);

            if (!exists)
                throw new NotFoundException("Không tìm thấy mẫu đánh giá");

            var setting = await _context.FeedbackSettings.FirstOrDefaultAsync(x => x.UnitCode == unitCode);

            if (setting is null)
            {
                setting = new FeedbackSetting { UnitCode = unitCode };
                _context.FeedbackSettings.Add(setting);
            }

            setting.TemplateCode = request.TemplateCode;
            setting.UpdatedAt = DateTimeOffset.UtcNow;

            await _context.SaveChangesSafeAsync();

            return await GetAsync(unitCode);
        }
    }
}
