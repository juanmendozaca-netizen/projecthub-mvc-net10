using ProjectHub.Web.Time;
using Xunit;

namespace ProjectHub.Tests.Services;

public class AppClockTests
{
    [Theory]
    [InlineData("2026-03-10T23:59:00Z", "2026-03-10")]
    [InlineData("2026-03-11T00:00:00Z", "2026-03-10")] // 19:00 en Lima: sigue siendo el día 10.
    [InlineData("2026-03-11T04:59:00Z", "2026-03-10")]
    [InlineData("2026-03-11T05:00:00Z", "2026-03-11")]
    public void DateAt_UsesTheLocalDayInLima(string instant, string expected)
    {
        var lima = TimeZoneInfo.FindSystemTimeZoneById(AppClock.DefaultTimeZoneId);

        var date = AppClock.DateAt(DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture), lima);

        Assert.Equal(DateOnly.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), date);
    }
}
