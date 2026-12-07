using QMS_System.ViewModels.CounterSession;

namespace QMS_System.Services.Interfaces
{
    public interface ICounterSessionSvc
    {
        Task<List<MyCounterResponse>> GetMyCountersAsync(int accountId);
        Task<OpenCounterSessionResponse> OpenAsync(int accountId, string counterCode);
    }
}
