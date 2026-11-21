using QMS_System.ViewModels.Account;

namespace QMS_System.Services.Interfaces
{
    public interface IAccountSvc
    {
        // ===== Tự phục vụ: user thao tác trên chính tài khoản của mình =====
        Task<AccountProfile> GetProfileAsync(int accountId);
        Task<AccountProfile> UpdateProfileAsync(int accountId, ProfileUpdate model);
        Task ChangePasswordAsync(int accountId, ChangePassword model);

        // ===== Quản trị: user có quyền thao tác trên tài khoản bất kỳ =====
        Task<List<AccountInfo>> GetAllAsync();
        Task<AccountInfo> CreateAsync(AccountCreate model);
        Task<AccountInfo> UpdateAsync(int id, AccountUpdate model);
        Task ResetPasswordAsync(int id, ResetPassword model);
        Task DeleteAsync(int id);
    }
}
