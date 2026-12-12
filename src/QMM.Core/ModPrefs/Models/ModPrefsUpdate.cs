using System.Diagnostics.CodeAnalysis;

using QMM.Core.Library.Models;

namespace QMM.Core.ModPrefs.Models;

/// <summary>
/// The result of <c>IModPrefsStore.UpdateAsync</c>: how it ended and, when the Game data folder is set, the load order
/// the change produced.
/// </summary>
public sealed record ModPrefsUpdate
{
    private ModPrefsUpdate(ModPrefsUpdateOutcome outcome, ModLoadOrder? result)
    {
        Outcome = outcome;
        Result = result;
    }

    /// <summary>
    /// The update when the Game data folder setting is empty.
    /// </summary>
    public static ModPrefsUpdate NotConfigured { get; } = new(ModPrefsUpdateOutcome.NotConfigured, null);

    /// <summary>
    /// How the update ended.
    /// </summary>
    public ModPrefsUpdateOutcome Outcome { get; }

    /// <summary>
    /// The load order the change produced (the file's content after the update); <see langword="null" /> exactly when
    /// <see cref="Outcome" /> is <see cref="ModPrefsUpdateOutcome.NotConfigured" />.
    /// </summary>
    public ModLoadOrder? Result { get; }

    /// <summary>
    /// Whether the Game data folder is set, so the change was applied to the file.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Result))]
    public bool IsConfigured => Outcome != ModPrefsUpdateOutcome.NotConfigured;

    /// <summary>
    /// The update when <paramref name="result" /> has the file's <c>Order</c> and <c>Disabled</c>.
    /// </summary>
    public static ModPrefsUpdate Unchanged(ModLoadOrder result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new ModPrefsUpdate(ModPrefsUpdateOutcome.Unchanged, result);
    }

    /// <summary>
    /// The update when <paramref name="result" /> was written.
    /// </summary>
    public static ModPrefsUpdate Changed(ModLoadOrder result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new ModPrefsUpdate(ModPrefsUpdateOutcome.Changed, result);
    }
}