using QMM.Core.Shell.Models;

namespace QMM.Core.Shell.Abstractions;

/// <summary>
/// The OS-specific command that opens a folder or URL (<c>explorer</c>, <c>xdg-open</c>, <c>open</c>).
/// </summary>
public interface IShellOpenCommandFactory
{
    /// <summary>
    /// Returns the command that opens <paramref name="target" />, an absolute folder path or an http(s) URL.
    /// </summary>
    ShellOpenCommand Create(string target);
}