using Microsoft.Extensions.Logging;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageMessageHandler" /> over <see cref="IWorkshopPageMessageParser" /> and
/// <see cref="IWorkshopNavigationPolicy" />. Holds no state, so it is transient.
/// </summary>
public sealed class WorkshopPageMessageHandler : IWorkshopPageMessageHandler
{
    private readonly IWorkshopPageMessageParser _messages;
    private readonly IWorkshopNavigationPolicy _policy;
    private readonly ILogger<WorkshopPageMessageHandler> _logger;

    public WorkshopPageMessageHandler(
        IWorkshopPageMessageParser messages,
        IWorkshopNavigationPolicy policy,
        ILogger<WorkshopPageMessageHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(logger);
        _messages = messages;
        _policy = policy;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Handle(string? body, IWorkshopPageMessageSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        switch (_messages.Parse(body))
        {
            case { Type: WorkshopPageMessage.UrlChangedType, Url: { } url } when _policy.Decide(url) == NavigationDecision.Load:
                sink.ShowPage(url);
                break;
            case { Type: WorkshopPageMessage.AddType, Id: { } id } message:
                sink.Add(id, message.Url is { } page && _policy.Decide(page) == NavigationDecision.Load ? page : null);
                break;
            case { Type: WorkshopPageMessage.RemoveType, Id: { } id }:
                sink.Remove(id);
                break;
            case { Type: WorkshopPageMessage.RequiredItemsType, Id: { } id, RequiredItems: { } required }:
                sink.RememberRequired(id, required);
                break;
            case { Type: WorkshopPageMessage.NoTilesType } message:
                _logger.LogWarning(
                    "The Workshop page script found no item tiles on {Url}; Steam may have changed its markup",
                    message.Url);
                break;
            default:
                break;
        }
    }
}