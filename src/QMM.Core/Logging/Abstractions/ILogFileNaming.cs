namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// The log file names: <c>qmm-&lt;yyyyMMdd&gt;T&lt;HHmmss&gt;Z.log</c> by UTC start time, continued in
/// <c>qmm-&lt;start&gt;_001.log</c>, <c>_002</c>, ... at the size limit.
/// </summary>
public interface ILogFileNaming
{
    /// <summary>
    /// The first file name of a run started at <paramref name="start" />.
    /// </summary>
    string FileName(DateTimeOffset start);

    /// <summary>
    /// A file-system search pattern (<c>*</c> wildcards) that finds every log file, and possibly other files that
    /// <see cref="IsLogFile" /> then rejects.
    /// </summary>
    string SearchPattern { get; }

    /// <summary>
    /// Whether <paramref name="fileName" /> is a QMM log file (first file or continuation).
    /// </summary>
    bool IsLogFile(string fileName);

    /// <summary>
    /// Whether <paramref name="fileName" /> is a log file of the run started at <paramref name="start" />.
    /// </summary>
    bool BelongsToRun(string fileName, DateTimeOffset start);
}