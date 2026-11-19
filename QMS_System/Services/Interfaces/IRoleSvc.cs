using QMS_System.ViewModels.Role;

namespace QMS_System.Services.Interfaces
{
    public interface IRoleSvc
    {
        Task<List<RoleListItem>> GetAllAsync();
        Task<RoleDetail> GetByIdAsync(int id);
        Task<RoleDetail> CreateAsync(RoleUpsert model);
        Task<RoleDetail> UpdateAsync(int id, RoleUpsert model);
        Task DeleteAsync(int id);
    }
}
