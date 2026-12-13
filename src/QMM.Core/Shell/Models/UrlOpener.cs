namespace QMM.Core.Shell.Models;

/// <summary>
/// The OS program that opens a web page or <c>steam://</c> link in the program registered for its scheme
/// (<c>rundll32 url.dll,FileProtocolHandler</c>, <c>xdg-open</c>). QMM.Platform registers the running OS's value as an
/// instance.
/// </summary>
/// <remarks>
/// Windows doesn't use <c>explorer</c> for addresses: explorer splits its command line at <c>,</c> and <c>=</c>, so an
/// address with a query such as <c>…/filedetails/?id=&lt;id&gt;</c> isn't recognised and explorer opens the Documents
/// folder instead.
/// </remarks>
/// <param name="FileName">The program to run.</param>
/// <param name="LeadingArgument">The argument given before the address, or <see langword="null" /> for none.</param>
/// <param name="ExitCodeIsReliable">
/// <see langword="false" /> for programs whose exit code doesn't mean failure, such as <c>rundll32</c>, which returns 0
/// whatever the function it runs did.
/// </param>
public sealed record UrlOpener(string FileName, string? LeadingArgument, bool ExitCodeIsReliable);