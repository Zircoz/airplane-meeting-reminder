using WpfApplication = System.Windows.Application;

namespace MeetingReminder;

public class AppController
{
    public static readonly double SlowSpeed   = 22;
    public static readonly double NormalSpeed = 14;
    public static readonly double FastSpeed   = 8;

    public static readonly int Alert15Min = 15;
    public static readonly int Alert10Min = 10;
    public static readonly int Alert5Min  = 5;

    public static readonly double HeightHigh   = 0.20;
    public static readonly double HeightMiddle = 0.40;
    public static readonly double HeightLow    = 0.70;

    public double FlightDuration
    {
        get => _flightDuration;
        set { _flightDuration = value; Settings.FlightDuration = value; }
    }

    public int AlertMinutesBefore
    {
        get => _alertMinutesBefore;
        set
        {
            _alertMinutesBefore = value;
            Settings.AlertMinutesBefore = value;
            _poller?.SetAlertMinutesBefore(value);
        }
    }

    public double FlightHeightRatio
    {
        get => _flightHeightRatio;
        set
        {
            _flightHeightRatio = value;
            Settings.FlightHeightRatio = value;
        }
    }

    public bool LoggingEnabled
    {
        get => _loggingEnabled;
        set
        {
            _loggingEnabled = value;
            Settings.LoggingEnabled = value;
            Logger.IsEnabled = value;
            if (value)
                Logger.Info("Logging enabled from menu");
        }
    }

    private double _flightDuration;
    private int _alertMinutesBefore;
    private double _flightHeightRatio;
    private bool _loggingEnabled;
    private readonly OutlookCalendarService _service = new();
    private CalendarPoller? _poller;
    private readonly List<AirplaneOverlayWindow> _overlayWindows = [];

    public AppController()
    {
        var savedDuration = Settings.FlightDuration;
        _flightDuration = savedDuration > 0 ? savedDuration : FastSpeed;

        var savedAlert = Settings.AlertMinutesBefore;
        _alertMinutesBefore = savedAlert > 0 ? savedAlert : Alert5Min;

        var savedHeight = Settings.FlightHeightRatio;
        _flightHeightRatio = savedHeight > 0 ? savedHeight : HeightMiddle;

        _loggingEnabled = Settings.LoggingEnabled;
        Logger.IsEnabled = _loggingEnabled;

        StartPolling();
    }

    public void TestAirplane()
    {
        var fake = new CalendarEvent(
            Guid.NewGuid().ToString(),
            "Test Meeting",
            DateTime.Now.AddMinutes(AlertMinutesBefore),
            DateTime.Now.AddMinutes(AlertMinutesBefore + 30));
        ShowAirplane(fake, AlertMinutesBefore);
    }

    private void StartPolling()
    {
        _poller?.Stop();
        _poller = new CalendarPoller(_service, AlertMinutesBefore);
        _poller.OnMeetingSoon = (ev, mins) =>
            WpfApplication.Current.Dispatcher.Invoke(() => ShowAirplane(ev, mins));
        _poller.Start();
    }

    private void ShowAirplane(CalendarEvent ev, int minutesUntil)
    {
        var window = new AirplaneOverlayWindow(
            ev.Title,
            minutesUntil,
            FlightDuration,
            FlightHeightRatio);
        _overlayWindows.Add(window);
        window.Closed += (_, _) => _overlayWindows.Remove(window);
        window.Show();
    }
}
