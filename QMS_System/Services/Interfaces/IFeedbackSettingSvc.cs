using QMS_System.ViewModels.FeedbackSetting;

namespace QMS_System.Services.Interfaces
{
    public interface IFeedbackSettingSvc
    {
        Task<FeedbackSettingResponse> GetAsync(string unitCode);
        Task<FeedbackSettingResponse> UpdateAsync(string unitCode, FeedbackSettingUpdateRequest request);
    }
}
