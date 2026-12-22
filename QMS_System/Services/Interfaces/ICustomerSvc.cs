using QMS_System.ViewModels.Customer;
using QMS_System.ViewModels;

namespace QMS_System.Services.Interfaces
{
    public interface ICustomerSvc
    {
        Task<PagedResponse<CustomerResponse>> GetListAsync(PagingRequest paging, CustomerFilterRequest filter);

        Task<CustomerDetailResponse> GetDetailAsync(int id);

        Task RegisterAsync(RegisterCustomerRequest request);

        Task VerifyAsync(VerifyOtpRequest request);

        Task ResendAsync(ResendOtpRequest request);

        Task<LoginCustomerResponse> LoginAsync(LoginCustomerRequest request);

        Task ForgotPasswordAsync(ForgotPasswordCustomerRequest request);

        Task ResetPasswordAsync(ResetPasswordCustomerRequest request);
    }
}
