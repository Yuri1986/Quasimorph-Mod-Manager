using System.Text;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Removal.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Removal.Abstractions;
using QMM.Core.Trash.Exceptions;
using QMM.Core.Trash.Models;

namespace QMM.App.Removal.Services;

/// <summary>
/// <see cref="IModRemovalWorkflow" /> on <see cref="IOperationGuard" />, <see cref="IDialogService" /> and
/// <see cref="IModRemover" />.
/// </summary>
public sealed class ModRemovalWorkflow(
    IOperationGuard guard,
    IDialogService dialogs,
    IOperationTracker tracker,
    IModRemover remover,
    ILogger<ModRemovalWorkflow> logger) : IModRemovalWorkflow
{
    /// <summary>
    /// The confirmation's button that removes the mod.
    /// </summary>
    public const string RemoveButton = "Remove";

    /// <summary>
    /// The confirmation's button that keeps the mod.
    /// </summary>
    public const string CancelButton = "Cancel";

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mod);
        if (await guard.EnsureAsync(Operation.Remove, cancellationToken) != GuardDecision.Proceed)
        {
            return false;
        }

        var name = mod.State?.Title ?? mod.Folder;
        var question = new StringBuilder()
            .Append("Remove ").Append(name).Append('?').AppendLine().AppendLine()
            .Append("The folder ").Append(mod.Folder).Append(" goes to the trash");
        if (mod.Source is ManualModSource)
        {
            question.Append(". QMM didn't install this mod, so it can't download it again");
        }

        question.Append('.');
        if (!await dialogs.ConfirmAsync("Remove mod", question.ToString(), RemoveButton, CancelButton))
        {
            return false;
        }

        using (tracker.Begin($"Removing {name}"))
        {
            try
            {
                var result = await remover.RemoveAsync(mod.Folder, cancellationToken);
                var notes = new List<string>(result.Warnings);
                if (result.Trash.Destination == TrashDestination.FallbackFolder)
                {
                    notes.Insert(0, $"The system trash didn't work, so the folder was moved to {result.Trash.FallbackPath}.");
                }

                if (notes.Count > 0)
                {
                    await dialogs.ShowMessageAsync("Mod removed", string.Join(Environment.NewLine + Environment.NewLine, notes));
                }

                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or TrashFailedException)
            {
                logger.LogError(exception, "Couldn't remove {ModFolder}", mod.Folder);
                await dialogs.ShowErrorAsync("Can't remove mod", exception.Message, ["Close"]);
                return false;
            }
        }
    }
}