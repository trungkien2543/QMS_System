using QMS_System.ViewModels.Counter;
using QMS_System.ViewModels.CounterSession;

namespace QMS_System.Services.Interfaces
{
    public interface ICounterSessionSvc
    {
        Task<List<MyCounterResponse>> GetMyCountersAsync(int accountId);
        Task<OpenCounterSessionResponse> OpenAsync(int accountId, string counterCode);
        Task<CounterReceivingResponse> SetReceivingAsync(int accountId, bool isReceiving);
        Task SetCounterOpenAsync(int accountId, bool isOpen);
    }
}
