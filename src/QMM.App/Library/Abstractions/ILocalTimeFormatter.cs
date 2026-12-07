namespace QMM.App.Library.Abstractions;

/// <summary>
/// Shows a time in the local time zone, the way the dialogs about mods show dates.
/// </summary>
public interface ILocalTimeFormatter
{
    /// <summary>
    /// <paramref name="time" /> in the local time zone as <c>yyyy-MM-dd HH:mm</c>.
    /// </summary>
    string FormatLocalTime(DateTimeOffset time);
}