using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using SysException = System.Exception;

namespace MeetingReminder;

/// Reads upcoming appointments from locally installed Outlook via COM interop.
public class OutlookCalendarService : ICalendarSourceProvider
{
    private const int OlFolderCalendar = 9;
    private const int OlOrganizerRecipientType = 0;

    public Task<IReadOnlyList<CalendarEvent>> FetchUpcomingEventsAsync()
    {
        var tcs = new TaskCompletionSource<IReadOnlyList<CalendarEvent>>();
        var thread = new Thread(() =>
        {
            try { tcs.SetResult(FetchEvents()); }
            catch (SysException ex) { tcs.SetException(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        return tcs.Task;
    }

    private IReadOnlyList<CalendarEvent> FetchEvents()
    {
        object? outlook = null;
        object? ns = null;
        object? calFolder = null;
        object? items = null;
        object? restricted = null;

        try
        {
            Logger.Info("Fetching Outlook calendar events...");
            var outlookType = Type.GetTypeFromProgID("Outlook.Application")
                ?? throw new InvalidOperationException("Outlook is not installed or COM is unavailable.");

            outlook = Activator.CreateInstance(outlookType)
                ?? throw new InvalidOperationException("Failed to create Outlook COM instance.");
            dynamic outlookApp = outlook;

            ns = outlookApp.GetNamespace("MAPI");
            dynamic namespaceObject = ns;

            calFolder = namespaceObject.GetDefaultFolder(OlFolderCalendar);
            dynamic calendarFolder = calFolder;
            items = calendarFolder.Items;
            dynamic calendarItems = items;

            calendarItems.Sort("[Start]");
            calendarItems.IncludeRecurrences = true;

            var now = DateTime.Now;
            var end = now.AddHours(1);
            const string fmt = "MM/dd/yyyy HH:mm";
            var filter = $"[Start] >= '{now.ToString(fmt, CultureInfo.InvariantCulture)}'" +
                         $" AND [Start] <= '{end.ToString(fmt, CultureInfo.InvariantCulture)}'";

            restricted = calendarItems.Restrict(filter);
            dynamic restrictedItems = restricted;

            string currentUserEmail = (namespaceObject.CurrentUser?.Address as string)?.ToLowerInvariant() ?? "";
            var events = new List<CalendarEvent>();

            foreach (object obj in restrictedItems)
            {
                try
                {
                    dynamic appt = obj;
                    string entryId = appt.EntryID as string ?? Guid.NewGuid().ToString("N");
                    string title = BuildBannerTitle(appt, currentUserEmail);
                    DateTime start = (DateTime)appt.Start;
                    DateTime endTime = (DateTime)appt.End;

                    events.Add(new CalendarEvent(
                        entryId,
                        title,
                        start,
                        endTime));
                }
                finally
                {
                    ReleaseComObject(obj);
                }
            }

            Logger.Info($"Fetched {events.Count} upcoming event(s): [{string.Join(", ", events.Select(e => $"\"{e.Title}\" @ {e.StartDate:HH:mm}"))}]");
            return events;
        }
        catch (SysException ex)
        {
            Logger.Error("Failed to fetch Outlook events", ex);
            return [];
        }
        finally
        {
            ReleaseComObject(restricted);
            ReleaseComObject(items);
            ReleaseComObject(calFolder);
            ReleaseComObject(ns);
            ReleaseComObject(outlook);
        }
    }

    /// Prefer "Meeting with <names>" when there are other attendees; fall back to the subject.
    private static string BuildBannerTitle(dynamic appt, string currentUserEmail)
    {
        string subject = appt.Subject as string ?? string.Empty;
        var fallback = string.IsNullOrWhiteSpace(subject) ? "Untitled Meeting" : subject;

        object? recipients = null;
        try
        {
            recipients = appt.Recipients;
            dynamic recipientCollection = recipients;
            var names = new List<string>();

            foreach (object obj in recipientCollection)
            {
                try
                {
                    dynamic recipient = obj;
                    // Skip the current user and the meeting organizer slot
                    string addr = (recipient.Address as string)?.ToLowerInvariant() ?? "";
                    if (addr == currentUserEmail) continue;
                    if ((int)recipient.Type == OlOrganizerRecipientType) continue;

                    string? name = recipient.Name as string;
                    if (!string.IsNullOrWhiteSpace(name))
                        names.Add(name);
                }
                finally
                {
                    ReleaseComObject(obj);
                }
            }

            return names.Count switch
            {
                0 => fallback,
                1 => $"Meeting with {names[0]}",
                2 => $"Meeting with {names[0]} and {names[1]}",
                _ => $"Meeting with {names[0]}, {names[1]} +{names.Count - 2} more"
            };
        }
        catch
        {
            return fallback;
        }
        finally
        {
            ReleaseComObject(recipients);
        }
    }

    private static void ReleaseComObject(object? comObject)
    {
        if (comObject is not null && Marshal.IsComObject(comObject))
        {
            Marshal.FinalReleaseComObject(comObject);
        }
    }
}
