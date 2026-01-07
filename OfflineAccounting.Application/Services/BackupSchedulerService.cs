using System;
using System.Timers;
using OfflineAccounting.Application.Services;

namespace OfflineAccounting.Application.Services
{
    /// <summary>
    /// Automatic backup scheduler service
    /// </summary>
    public class BackupSchedulerService : IDisposable
    {
        private readonly BackupService _backupService;
        private System.Timers.Timer? _timer;
        private bool _isRunning;

        public event EventHandler<BackupResult>? BackupCompleted;
        public event EventHandler<string>? BackupFailed;

        public bool IsRunning => _isRunning;

        public BackupSchedulerService(BackupService backupService)
        {
            _backupService = backupService;
        }

        /// <summary>
        /// Start automatic backups
        /// </summary>
        public void Start(int intervalHours = 24)
        {
            if (_isRunning)
                return;

            var intervalMs = TimeSpan.FromHours(intervalHours).TotalMilliseconds;
            _timer = new System.Timers.Timer(intervalMs);
            _timer.Elapsed += Timer_Elapsed;
            _timer.AutoReset = true;
            _timer.Start();

            _isRunning = true;

            // Run first backup immediately
            _ = PerformBackupAsync();
        }

        /// <summary>
        /// Stop automatic backups
        /// </summary>
        public void Stop()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Dispose();
                _timer = null;
            }

            _isRunning = false;
        }

        private async void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            await PerformBackupAsync();
        }

        private async System.Threading.Tasks.Task PerformBackupAsync()
        {
            try
            {
                var result = await _backupService.CreateBackupAsync();
                
                if (result.Success)
                {
                    // Cleanup old backups
                    _backupService.CleanupOldBackups(30);
                    
                    BackupCompleted?.Invoke(this, result);
                }
                else
                {
                    BackupFailed?.Invoke(this, result.Message);
                }
            }
            catch (Exception ex)
            {
                BackupFailed?.Invoke(this, ex.Message);
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
