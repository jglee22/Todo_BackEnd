using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace TodoAPI.Services
{
    public class BackgroundNotificationService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BackgroundNotificationService> _logger;
        private readonly TimeSpan _period = TimeSpan.FromMinutes(30); // 30분마다 체크

        public BackgroundNotificationService(
            IServiceProvider serviceProvider,
            ILogger<BackgroundNotificationService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("백그라운드 알림 서비스가 시작되었습니다.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                        
                        _logger.LogInformation("마감일 알림 체크를 시작합니다...");
                        await notificationService.CheckDueDateRemindersAsync();
                        _logger.LogInformation("마감일 알림 체크가 완료되었습니다.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "백그라운드 알림 서비스에서 오류가 발생했습니다.");
                }

                // 다음 체크까지 대기
                await Task.Delay(_period, stoppingToken);
            }

            _logger.LogInformation("백그라운드 알림 서비스가 중지되었습니다.");
        }
    }
}
