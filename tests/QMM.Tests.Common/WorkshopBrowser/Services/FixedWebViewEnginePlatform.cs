using QMM.Core.WorkshopBrowser.Abstractions;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// An <see cref="IWebViewEnginePlatform" /> with a fixed hint.
/// </summary>
public sealed class FixedWebViewEnginePlatform : IWebViewEnginePlatform
{
    /// <summary>
    /// The hint every test sees.
    /// </summary>
    public const string Hint = "Install the fake engine.";

    /// <inheritdoc />
    public string MissingEngineHint => Hint;
}