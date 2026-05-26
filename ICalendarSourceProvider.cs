namespace MeetingReminder;

public interface ICalendarSourceProvider
{
    Task<IReadOnlyList<CalendarEvent>> FetchUpcomingEventsAsync();
}
