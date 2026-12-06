using System.Text;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;

namespace QMM.App.Installation.Services;

/// <summary>
/// <see cref="IDuplicateResolver" /> that asks in a dialog: "Replace", "Keep both" or "Cancel". Closing the dialog
/// without a button cancels. When replacing would switch a Workshop or GitHub mod to an archive, the dialog says so.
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

    public DialogDuplicateResolver(IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        _dialogs = dialogs;
    }

    /// <inheritdoc />
    public async Task<DuplicateResolution> ResolveAsync(
        DuplicateConflict conflict,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conflict);
        var message = new StringBuilder()
            .Append(conflict.Title).Append(" has the UniqueModName ").Append(conflict.UniqueModName)
            .Append(", which these folders already use:").AppendLine().AppendLine();
        foreach (var folder in conflict.OtherFolders)
        {
            message.Append("• ").AppendLine(folder);
        }

        message.AppendLine()
            .Append("Replace sends them to the trash. Keep both installs into ").Append(conflict.TargetFolder)
            .Append(" anyway and leaves the duplicate in the Problems panel.");
        if (conflict.FoldersLosingUpdates.Count > 0)
        {
            message.AppendLine().AppendLine()
                .Append("QMM updates ").Append(string.Join(", ", conflict.FoldersLosingUpdates))
                .Append(" automatically. Replacing it switches the mod's source to this archive, which can't be updated ")
                .Append("automatically: you'd re-import a newer archive instead.");
        }

        var dialog = new MessageDialogViewModel(
            DialogKind.Question,
            "Duplicate mod",
            message.ToString(),
            [ReplaceButton, KeepBothButton, CancelButton]);
        var clicked = await _dialogs.ShowDialogAsync(dialog);
        return clicked switch
        {
            ReplaceButton => DuplicateResolution.Replace,
            KeepBothButton => DuplicateResolution.KeepBoth,
            _ => DuplicateResolution.Cancel,
        };
    }
}