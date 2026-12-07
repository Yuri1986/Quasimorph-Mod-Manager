using System.Globalization;

using QMM.App.Library.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="ILocalTimeFormatter" /> in the local time zone of <see cref="TimeProvider" />.
/// </summary>
public sealed class LocalTimeFormatter : ILocalTimeFormatter
{
    private readonly TimeProvider _time;

    public LocalTimeFormatter(TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        _time = time;
    }

    /// <inheritdoc />
    public string FormatLocalTime(DateTimeOffset time) =>
        TimeZoneInfo.ConvertTime(time, _time.LocalTimeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}