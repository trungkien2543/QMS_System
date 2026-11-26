using QMS_System.ViewModels;
using QMS_System.ViewModels.Unit;

namespace QMS_System.Services
{
    public interface IUnitSvc
    {
        Task<List<GetUnitResponse>> GetAllAsync();
        Task<GetUnitResponse> GetByCodeAsync(string code);
        Task<GetUnitResponse> CreateAsync(CreateUnitRequest model);
        Task<GetUnitResponse> UpdateAsync(string code, UpdateUnitRequest model);
        Task DeleteAsync(string code);
    }
}
