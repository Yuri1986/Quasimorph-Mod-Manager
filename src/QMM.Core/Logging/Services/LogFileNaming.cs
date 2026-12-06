using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Core.Logging.Abstractions;

namespace QMM.Core.Logging.Services;

/// <summary>
/// <see cref="ILogFileNaming" /> for <c>qmm-&lt;yyyyMMdd&gt;T&lt;HHmmss&gt;Z.log</c> and its <c>_NNN</c> continuations.
/// The continuation suffix is the one Serilog's file sink appends when it rolls on the size limit.
/// </summary>
public sealed partial class LogFileNaming : ILogFileNaming
{
    private const string Prefix = "qmm-";
    private const string Extension = ".log";

    /// <inheritdoc />
    public string SearchPattern => Prefix + "*" + Extension;

    /// <inheritdoc />
    public string FileName(DateTimeOffset start) => Stem(start) + Extension;

    /// <inheritdoc />
    public bool IsLogFile(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return LogFilePattern().IsMatch(fileName);
    }

    /// <inheritdoc />
    public bool BelongsToRun(string fileName, DateTimeOffset start)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        var stem = Stem(start);
        return IsLogFile(fileName)
               && fileName.StartsWith(stem, StringComparison.OrdinalIgnoreCase)
               && fileName.AsSpan(stem.Length)[0] is '.' or '_';
    }

    private static string Stem(DateTimeOffset start) =>
        Prefix + start.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^qmm-\d{8}T\d{6}Z(_\d{3,})?\.log$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LogFilePattern();
}