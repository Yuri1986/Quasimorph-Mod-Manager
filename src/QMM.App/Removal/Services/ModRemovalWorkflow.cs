using System.Text;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Library.Abstractions;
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
public sealed class ModRemovalWorkflow : IModRemovalWorkflow
{
    /// <summary>
    /// The confirmation's button that removes the mod.
    /// </summary>
    public const string RemoveButton = "Remove";

    /// <summary>
    /// The confirmation's button that keeps the mod.
    /// </summary>
    public const string CancelButton = "Cancel";

    private readonly IOperationGuard _guard;
    private readonly IDialogService _dialogs;
    private readonly IOperationTracker _tracker;
    private readonly IModRemover _remover;
    private readonly IModDisplayFormatter _formatter;
    private readonly IShortListFormatter _shortList;
    private readonly ILogger<ModRemovalWorkflow> _logger;

    public ModRemovalWorkflow(
        IOperationGuard guard,
        IDialogService dialogs,
        IOperationTracker tracker,
        IModRemover remover,
        IModDisplayFormatter formatter,
        IShortListFormatter shortList,
        ILogger<ModRemovalWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(remover);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(shortList);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _dialogs = dialogs;
        _tracker = tracker;
        _remover = remover;
        _formatter = formatter;
        _shortList = shortList;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mod);
        if (await _guard.EnsureAsync(Operation.Remove, cancellationToken) != GuardDecision.Proceed)
        {
            return false;
        }

        var name = NameOf(mod);
        var question = new StringBuilder()
            .Append("Remove ").Append(name).Append('?').AppendLine().AppendLine()
            .Append("The folder ").Append(mod.Folder).Append(" goes to the trash");
        if (mod.Source is ManualModSource)
        {
            question.Append(". QMM didn't install this mod, so it can't download it again");
        }

        question.Append('.');
        if (!await _dialogs.ConfirmAsync("Remove mod", question.ToString(), RemoveButton, CancelButton))
        {
            return false;
        }

        var outcome = await RemoveOneAsync(mod, cancellationToken);
        if (outcome.Error is { } error)
        {
            await _dialogs.ShowErrorAsync("Can't remove mod", error);
        }
        else if (outcome.Notes.Count > 0)
        {
            await _dialogs.ShowMessageAsync("Mod removed", string.Join(DialogTexts.Paragraph, outcome.Notes));
        }

        return outcome.Removed;
    }

    /// <inheritdoc />
    public async Task<int> RemoveAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);
        switch (mods.Count)
        {
            case 0:
                return 0;
            case 1:
                return await RemoveAsync(mods[0], cancellationToken) ? 1 : 0;
            default:
                break;
        }

        if (await _guard.EnsureAsync(Operation.Remove, cancellationToken) != GuardDecision.Proceed
            || !await _dialogs.ConfirmAsync("Remove mods", ManyQuestion(mods), RemoveButton, CancelButton))
        {
            return 0;
        }

        var removed = 0;
        var notes = new List<string>();
        var errors = new List<string>();
        foreach (var mod in mods)
        {
            var outcome = await RemoveOneAsync(mod, cancellationToken);
            if (outcome.Removed)
            {
                removed++;
            }

            notes.AddRange(outcome.Notes);
            if (outcome.Error is { } error)
            {
                errors.Add($"{NameOf(mod)}: {error}");
            }
        }

        if (errors.Count > 0)
        {
            var message = $"Removed {removed} of {mods.Count} mods. These couldn't be removed:{DialogTexts.Paragraph}"
                + string.Join(Environment.NewLine, errors);
            if (notes.Count > 0)
            {
                message += DialogTexts.Paragraph + string.Join(DialogTexts.Paragraph, notes);
            }

            await _dialogs.ShowErrorAsync("Can't remove every mod", message);
        }
        else if (notes.Count > 0)
        {
            await _dialogs.ShowMessageAsync("Mods removed", string.Join(DialogTexts.Paragraph, notes));
        }

        return removed;
    }

    private string NameOf(InstalledMod mod) => _formatter.FormatTitle(mod);

    private string ManyQuestion(IReadOnlyList<InstalledMod> mods)
    {
        var question = new StringBuilder()
            .Append("Remove these ").Append(mods.Count).Append(" mods?").AppendLine().AppendLine();
        foreach (var line in _shortList.Lines([.. mods.Select(NameOf)]))
        {
            question.Append(line).AppendLine();
        }

        question.AppendLine().Append("Their folders go to the trash.");
        var manual = mods.Count(mod => mod.Source is ManualModSource);
        if (manual > 0)
        {
            question.Append(' ').Append(manual == 1
                ? "QMM didn't install one of them, so it can't download it again."
                : $"QMM didn't install {manual} of them, so it can't download them again.");
        }

        return question.ToString();
    }

    private async Task<RemovalOutcome> RemoveOneAsync(InstalledMod mod, CancellationToken cancellationToken)
    {
        using (_tracker.Begin($"Removing {NameOf(mod)}"))
        {
            try
            {
                var result = await _remover.RemoveAsync(mod.Folder, cancellationToken);
                var notes = new List<string>(result.Warnings);
                if (result.Trash.Destination == TrashDestination.FallbackFolder)
                {
                    notes.Insert(0, $"The system trash didn't work, so the folder was moved to {result.Trash.FallbackPath}.");
                }

                return new RemovalOutcome(true, notes, null);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or TrashFailedException)
            {
                _logger.LogError(exception, "Couldn't remove {ModFolder}", mod.Folder);
                return new RemovalOutcome(false, [], exception.Message);
            }
        }
    }

    // Used only by this class: what removing one folder gave.
    private sealed record RemovalOutcome(bool Removed, IReadOnlyList<string> Notes, string? Error);
}