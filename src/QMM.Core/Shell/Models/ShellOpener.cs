namespace QMM.Core.Shell.Models;

/// <summary>
/// The OS program that opens a folder or file given as its only argument (<c>explorer</c>, <c>xdg-open</c>). Web
/// addresses go through <see cref="UrlOpener" />. QMM.Platform registers the running OS's value as an instance.
/// </summary>
/// <param name="FileName">The program to run.</param>
/// <param name="ExitCodeIsReliable">
/// <see langword="false" /> for programs whose exit code doesn't mean failure, such as <c>explorer</c>, which returns 1
/// after opening a window.
/// </param>
public sealed record ShellOpener(string FileName, bool ExitCodeIsReliable);