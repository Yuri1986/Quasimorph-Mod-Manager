using QMM.Core.Processes.Models;

namespace QMM.Core.Shell.Models;

/// <summary>
/// The process that opens a folder or URL with the OS.
/// </summary>
/// <param name="Request">What to start.</param>
/// <param name="ExitCodeIsReliable">
/// <see langword="false" /> for programs whose exit code doesn't mean failure, such as <c>explorer</c>, which returns 1
/// after opening a window.
/// </param>
public sealed record ShellOpenCommand(ProcessRequest Request, bool ExitCodeIsReliable);