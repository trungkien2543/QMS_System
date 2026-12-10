using QMS_System.Services.Interfaces;

namespace QMS_System.Workers
{
    public class TicketTransferWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<TicketTransferWorker> _logger;

        public TicketTransferWorker(IServiceScopeFactory scopeFactory, ILogger<TicketTransferWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var svc = scope.ServiceProvider.GetRequiredService<ITicketTransferSvc>();
                    await svc.ProcessExpiredAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi xử lý yêu cầu chuyển quầy quá hạn");
                }
            }
        }
    }
}
