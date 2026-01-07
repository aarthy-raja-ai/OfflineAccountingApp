using System;
using System.IO;
using System.Threading;

namespace OfflineAccounting.Infrastructure.Logging
{
    public interface ILoggingService
    {
        void LogInformation(string message);
        void LogWarning(string message);
        void LogError(string message, Exception? ex = null);
    }

    public class LoggingService : ILoggingService
    {
        private readonly string _logFilePath;
        private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

        public LoggingService()
        {
            _logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs.txt");
        }

        public void LogInformation(string message) => Log("INFO", message);
        public void LogWarning(string message) => Log("WARN", message);
        public void LogError(string message, Exception? ex = null)
        {
            string fullMessage = message;
            if (ex != null)
            {
                fullMessage += $"\nException: {ex.Message}\nStackTrace: {ex.StackTrace}";
                if (ex.InnerException != null)
                {
                    fullMessage += $"\nInner Exception: {ex.InnerException.Message}\nInner StackTrace: {ex.InnerException.StackTrace}";
                }
            }
            Log("ERROR", fullMessage);
        }

        private void Log(string level, string message)
        {
            _semaphore.Wait();
            try
            {
                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}--------------------------------{Environment.NewLine}";
                File.AppendAllText(_logFilePath, logEntry);
            }
            catch
            {
                // Fallback to console if file logging fails
                Console.WriteLine($"Logging failed: {message}");
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }
}
