using System.Net;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// A failed Steam Web API call, ready to show in the UI.
/// </summary>
/// <param name="Kind">What went wrong.</param>
/// <param name="Message">A short description for the user.</param>
/// <param name="StatusCode">The HTTP status, for <see cref="WorkshopApiErrorKind.HttpStatus" />.</param>
public sealed record WorkshopApiError(WorkshopApiErrorKind Kind, string Message, HttpStatusCode? StatusCode = null);