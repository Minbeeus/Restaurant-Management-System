using Microsoft.Extensions.Logging;

namespace Restaurant.Web.Services;

public class FileLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName)
    {
        return new FileLogger(categoryName);
    }

    public void Dispose() { }
}

public class FileLogger : ILogger
{
    private static readonly object _lock = new();
    private readonly string _categoryName;

    public FileLogger(string categoryName)
    {
        _categoryName = categoryName;
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel)) return;
        
        var message = formatter(state, exception);
        var log = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] [{logLevel}] {_categoryName}: {message}\n";
        if (exception != null)
        {
            log += exception.ToString() + "\n";
        }
        
        lock (_lock)
        {
            try
            {
                var logDir = Path.Combine(AppContext.BaseDirectory, "logs");
                if (!Directory.Exists(logDir))
                {
                    Directory.CreateDirectory(logDir);
                }
                var logFile = Path.Combine(logDir, $"blazor_{DateTime.UtcNow:yyyyMMdd}.log");
                System.IO.File.AppendAllText(logFile, log);
            }
            catch { }
        }
    }
}
