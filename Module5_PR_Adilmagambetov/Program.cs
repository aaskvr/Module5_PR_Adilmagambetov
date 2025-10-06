
using System;
using System.IO;
using System.Text.Json;
using System.Threading;

public enum LogLevel
{
    INFO = 1,
    WARNING = 2,
    ERROR = 3
}

public class LoggerConfig
{
    public LogLevel LogLevel { get; set; } = LogLevel.INFO;
    public string LogFilePath { get; set; } = "app.log";
}

public sealed class Logger
{
    private static readonly Lazy<Logger> instance = new Lazy<Logger>(() => new Logger());
    private static readonly object lockObj = new object();

    private LogLevel currentLevel;
    private string logFilePath;

    private Logger()
    {
        LoadConfig("loggerConfig.json");
    }

    public static Logger GetInstance() => instance.Value;

    public void SetLogLevel(LogLevel level)
    {
        lock (lockObj)
        {
            currentLevel = level;
        }
    }

    public void Log(string message, LogLevel level)
    {
        if (level < currentLevel) return;

        string logMessage = $"{DateTime.Now} [{level}] {message}";
        lock (lockObj)
        {
            File.AppendAllText(logFilePath, logMessage + Environment.NewLine);
        }
    }

    private void LoadConfig(string configFile)
    {
        if (File.Exists(configFile))
        {
            string json = File.ReadAllText(configFile);
            var config = JsonSerializer.Deserialize<LoggerConfig>(json);
            currentLevel = config.LogLevel;
            logFilePath = config.LogFilePath;
        }
        else
        {
            currentLevel = LogLevel.INFO;
            logFilePath = "app.log";
        }
    }
}

public class LogReader
{
    private string filePath;
    public LogReader(string filePath) => this.filePath = filePath;

    public void ReadLogs(LogLevel filterLevel)
    {
        if (!File.Exists(filePath))
        {
            Console.WriteLine("Log file not found.");
            return;
        }

        foreach (var line in File.ReadAllLines(filePath))
        {
            if (line.Contains($"[{filterLevel}]"))
                Console.WriteLine(line);
        }
    }
}

class Program
{
    static void Worker(string name, LogLevel level)
    {
        var logger = Logger.GetInstance();
        for (int i = 0; i < 5; i++)
        {
            logger.Log($"{name} message {i}", level);
            Thread.Sleep(100);
        }
    }

    static void Main()
    {
        Thread t1 = new Thread(() => Worker("Thread1", LogLevel.INFO));
        Thread t2 = new Thread(() => Worker("Thread2", LogLevel.WARNING));
        Thread t3 = new Thread(() => Worker("Thread3", LogLevel.ERROR));

        t1.Start();
        t2.Start();
        t3.Start();

        t1.Join();
        t2.Join();
        t3.Join();

        Console.WriteLine("Logs written. Reading ERROR logs:");
        var reader = new LogReader("app.log");
        reader.ReadLogs(LogLevel.ERROR);
    }
}

