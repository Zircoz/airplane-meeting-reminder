using System.Diagnostics;
using System.IO;

namespace MeetingReminder;

/// Simple append-only file logger.
/// Log file: %LOCALAPPDATA%\MeetingReminder\meeting-reminder.log
public static class Logger
{
    private static readonly string LogPath;
    private static readonly object Lock = new();

    public static bool IsEnabled { get; set; }

    static Logger()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MeetingReminder");
        Directory.CreateDirectory(dir);
        LogPath = Path.Combine(dir, "meeting-reminder.log");
    }

    public static void Info(string message)  => Write("INFO ", message);
    public static void Error(string message, Exception? ex = null)
    {
        Write("ERROR", ex == null ? message : $"{message}: {ex}");
    }

    public static void OpenLogFile()
    {
        try
        {
            if (!File.Exists(LogPath))
                File.WriteAllText(LogPath, string.Empty);

            Process.Start(new ProcessStartInfo
            {
                FileName = LogPath,
                UseShellExecute = true
            });
        }
        catch { /* never let logging helpers crash the app */ }
    }

    private static void Write(string level, string message)
    {
        if (!IsEnabled) return;

        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
        lock (Lock)
        {
            try { File.AppendAllText(LogPath, line + Environment.NewLine); }
            catch { /* never let logging crash the app */ }
        }
    }
}
