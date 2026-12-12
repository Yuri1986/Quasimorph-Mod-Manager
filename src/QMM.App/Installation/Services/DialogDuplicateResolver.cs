using System.Text;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Library.Abstractions;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;

namespace QMM.App.Installation.Services;

/// <summary>
/// <see cref="IDuplicateResolver" /> that asks in a dialog: "Replace", "Keep both" or "Cancel". Closing the dialog
/// without a button cancels. It names the source of the mod being installed; when replacing would switch a Workshop or
/// GitHub mod to a source QMM can't update, the dialog says so.
/// </summary>
public sealed class DialogDuplicateResolver : IDuplicateResolver
{
    /// <summary>
    /// The button that replaces the other folders.
    /// </summary>
    public const string ReplaceButton = "Replace";

    /// <summary>
    /// The button that installs anyway.
    /// </summary>
    public const string KeepBothButton = "Keep both";

    /// <summary>
    /// The button that doesn't install.
    /// </summary>
    public const string CancelButton = "Cancel";

    private readonly IDialogService _dialogs;
    private readonly IModLabelFormatter _labels;

    public DialogDuplicateResolver(IDialogService dialogs, IModLabelFormatter labels)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(labels);
        _dialogs = dialogs;
        _labels = labels;
    }

    /// <inheritdoc />
    public async Task<DuplicateResolution> ResolveAsync(
        DuplicateConflict conflict,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conflict);
        var source = _labels.FormatSource(conflict.Source);
        var message = new StringBuilder()
            .Append(conflict.Title).Append(" (").Append(source).Append(") has the UniqueModName ").Append(conflict.UniqueModName)
            .Append(", which these folders already use:").AppendLine().AppendLine();
        foreach (var folder in conflict.OtherFolders)
        {
            message.Append("• ").AppendLine(folder);
        }

        message.AppendLine()
            .Append("Replace: sends them to the trash.").AppendLine()
            .Append("Keep both: installs it into ").Append(conflict.TargetFolder)
            .Append(" anyway; both copies then show a warning in the list.");
        if (conflict.FoldersLosingUpdates.Count > 0)
        {
            message.AppendLine().AppendLine()
                .Append("QMM updates ").Append(string.Join(", ", conflict.FoldersLosingUpdates))
                .Append(" automatically. Replacing it switches the mod's source to ").Append(source)
                .Append(", which QMM can't update automatically: you'd import a newer copy instead.");
        }

        return await _dialogs.ChooseAsync(
            DialogKind.Question,
            "Duplicate mod",
            message.ToString(),
            [
                new DialogChoice<DuplicateResolution>(ReplaceButton, DuplicateResolution.Replace),
                new DialogChoice<DuplicateResolution>(KeepBothButton, DuplicateResolution.KeepBoth),
                new DialogChoice<DuplicateResolution>(CancelButton, DuplicateResolution.Cancel),
            ]);
    }
}