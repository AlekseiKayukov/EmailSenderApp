namespace EmailSenderApp.Services
{
    public class LoggingService
    {
        private readonly Action<string> _logCallback;

        public LoggingService(Action<string> logCallback)
        {
            _logCallback = logCallback;
        }

        public void Log(string message)
        {
            _logCallback?.Invoke($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }
}
