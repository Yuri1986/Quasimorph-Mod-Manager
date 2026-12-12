namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// A failed Steam Web API call, ready to show in the UI.
/// </summary>
/// <param name="Kind">What went wrong.</param>
/// <param name="Message">A short description for the user.</param>
public sealed record WorkshopApiError(WorkshopApiErrorKind Kind, string Message);