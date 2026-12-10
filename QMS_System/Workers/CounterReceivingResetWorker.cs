
using Microsoft.EntityFrameworkCore;
using QMS_System.Helpers;
using QMS_System.Models;

namespace QMS_System.Workers
{
    public class CounterReceivingResetWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<CounterReceivingResetWorker> _logger;

        public CounterReceivingResetWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<CounterReceivingResetWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var delay = TimeSpan.FromMinutes(1);   // nếu lỗi thì thử lại sau 1 phút

                try
                {
                    // Chạy ngay lúc khởi động để bù trường hợp server tắt đúng lúc qua ngày
                    await ResumePausedCountersAsync();

                    // Cộng thêm 10 giây để chắc chắn đã sang ngày mới khi tỉnh dậy
                    delay = TimeHelper.TimeUntilNextMidnight() + TimeSpan.FromSeconds(10);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Không thể bật lại nhận số cho các quầy");
                }

                await Task.Delay(delay, stoppingToken);
            }
        }

        // Bật lại các quầy bị ngưng từ trước hôm nay
        private async Task ResumePausedCountersAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MyDBContext>();

            // Đầu ngày Việt Nam, chuyển sang UTC trước khi truy vấn PostgreSQL
            var todayStart = TimeHelper.TodayStart().ToUniversalTime();


            var count = await db.Counters
                .Where(c => c.OperatingStatus == CounterOperatingStatus.Paused
                         && (c.PausedAt == null || c.PausedAt < todayStart))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(c => c.OperatingStatus, CounterOperatingStatus.Processing)
                    .SetProperty(c => c.PausedAt, (DateTimeOffset?)null));

            if (count > 0)
                _logger.LogInformation("Đã bật lại nhận số cho {Count} quầy", count);
        }
    }
}
