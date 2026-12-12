namespace QMM.App.Settings.Models;

/// <summary>
/// What a folder setting's detection does with the folder already in the box.
/// </summary>
public enum DetectMode
{
    /// <summary>
    /// Only an empty box takes the first candidate (the first-run wizard).
    /// </summary>
    FillEmpty,

    /// <summary>
    /// The first candidate replaces what is in the box ("Detect again").
    /// </summary>
    Overwrite,
}