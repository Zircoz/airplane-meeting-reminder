using System.IO;
using System.Text.Json;

namespace MeetingReminder;

internal static class Settings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MeetingReminder", "settings.json");

    private record SettingsData(
        double FlightDuration = 0,
        int AlertMinutesBefore = 0,
        double FlightHeightRatio = 0,
        bool LoggingEnabled = false);

    private static SettingsData Read()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var data = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(FilePath));
                return data ?? new SettingsData();
            }
        }
        catch { }

        return new SettingsData();
    }

    private static void Write(SettingsData data)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(data));
        }
        catch { }
    }

    public static double FlightDuration
    {
        get
        {
            var data = Read();
            return data.FlightDuration;
        }
        set
        {
            var data = Read();
            Write(data with { FlightDuration = value });
        }
    }

    public static int AlertMinutesBefore
    {
        get
        {
            var data = Read();
            return data.AlertMinutesBefore;
        }
        set
        {
            var data = Read();
            Write(data with { AlertMinutesBefore = value });
        }
    }

    public static double FlightHeightRatio
    {
        get
        {
            var data = Read();
            return data.FlightHeightRatio;
        }
        set
        {
            var data = Read();
            Write(data with { FlightHeightRatio = value });
        }
    }

    public static bool LoggingEnabled
    {
        get
        {
            var data = Read();
            return data.LoggingEnabled;
        }
        set
        {
            var data = Read();
            Write(data with { LoggingEnabled = value });
        }
    }
}
