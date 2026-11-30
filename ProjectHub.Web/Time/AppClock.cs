namespace ProjectHub.Web.Time;

// "Hoy" según la zona horaria de la aplicación. Los instantes se siguen guardando en UTC;
// esto solo se usa para las fechas sin hora (inicio, fecha límite y vencimientos).
public static class AppClock
{
    public const string DefaultTimeZoneId = "America/Lima";

    private static TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(DefaultTimeZoneId);

    public static DateOnly Today => DateAt(DateTimeOffset.UtcNow, _timeZone);

    // Se llama una sola vez al arrancar. Un identificador inválido detiene la aplicación.
    public static void Configure(string? timeZoneId)
    {
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            string.IsNullOrWhiteSpace(timeZoneId) ? DefaultTimeZoneId : timeZoneId);
    }

    public static DateOnly DateAt(DateTimeOffset instant, TimeZoneInfo timeZone)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, timeZone).DateTime);
    }
}
