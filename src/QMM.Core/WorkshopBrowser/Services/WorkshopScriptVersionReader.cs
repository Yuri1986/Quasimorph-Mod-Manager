using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Core.WorkshopBrowser.Abstractions;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopScriptVersionReader" /> that accepts <c>// qmm-workshop-script: N</c> as the script's first line,
/// with any spacing around the parts. A byte order mark before it is ignored.
/// </summary>
public sealed partial class WorkshopScriptVersionReader : IWorkshopScriptVersionReader
{
    /// <inheritdoc />
    public int? ReadVersion(string script)
    {
        ArgumentNullException.ThrowIfNull(script);

        var end = script.IndexOfAny(['\r', '\n']);
        var firstLine = (end < 0 ? script : script[..end]).TrimStart('﻿');
        var match = VersionComment().Match(firstLine);
        return match.Success
            && int.TryParse(match.Groups["version"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var version)
            ? version
            : null;
    }

    [GeneratedRegex(@"^\s*//\s*qmm-workshop-script\s*:\s*(?<version>[0-9]+)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionComment();
}