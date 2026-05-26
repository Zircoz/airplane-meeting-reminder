using Timer = System.Threading.Timer;

namespace MeetingReminder;

public class CalendarPoller
{
    public Action<CalendarEvent, int>? OnMeetingSoon { get; set; }

    private readonly ICalendarSourceProvider _service;
    private int _alertMinutesBefore;
    private Timer? _timer;
    // Persists across poll cycles so we don't fire the same alert twice
    private readonly HashSet<string> _notifiedIds = [];

    public CalendarPoller(ICalendarSourceProvider service, int alertMinutesBefore)
    {
        _service = service;
        _alertMinutesBefore = alertMinutesBefore;
    }

    public void SetAlertMinutesBefore(int minutes)
    {
        _alertMinutesBefore = minutes;
    }

    public void Start()
    {
        Poll();
        _timer = new Timer(_ => Poll(), null,
            TimeSpan.FromSeconds(60),
            TimeSpan.FromSeconds(60));
    }

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void Poll()
    {
        Task.Run(async () =>
        {
            try
            {
                var events = await _service.FetchUpcomingEventsAsync();
                var now = DateTime.Now;
                var alertWindowLow = _alertMinutesBefore - 1;
                var alertWindowHigh = _alertMinutesBefore + 1;
                foreach (var ev in events)
                {
                    var minutesRemaining = (ev.StartDate - now).TotalMinutes;
                    var minutes = (int)Math.Round(minutesRemaining);
                    if (minutes < alertWindowLow || minutes > alertWindowHigh) continue;
                    if (_notifiedIds.Contains(ev.Id)) continue;

                    _notifiedIds.Add(ev.Id);
                    Logger.Info($"Alerting: \"{ev.Title}\" in {minutes} minute(s)");
                    OnMeetingSoon?.Invoke(ev, minutes);
                }
            }
            catch (Exception ex) { Logger.Error("Poll error", ex); }
        });
    }
}
