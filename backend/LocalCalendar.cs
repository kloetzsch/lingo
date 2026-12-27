namespace Lingo.Api;

/// <summary>Kalendertage in der Zeitzone des Nutzers statt in UTC.</summary>
public class LocalCalendar(TimeProvider time, TimeZoneInfo zone)
{
    public DateOnly Today => DateOf(time.GetUtcNow());

    public DateOnly DateOf(DateTimeOffset moment) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime);
}
