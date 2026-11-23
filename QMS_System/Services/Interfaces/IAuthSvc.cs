using QMS_System.ViewModels.Auth;

namespace QMS_System.Services.Interfaces
{
    public interface IAuthSvc
    {
        Task<LoginResult> LoginAsync(Login model);
        Task ForgotPasswordAsync(ForgotPassword model);
        Task ConfirmForgotPasswordAsync(ConfirmForgotPassword model);
    }
}
