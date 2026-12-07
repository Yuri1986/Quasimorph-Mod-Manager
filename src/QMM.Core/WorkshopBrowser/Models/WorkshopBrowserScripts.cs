namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// Scripts the Workshop browser runs in its pages.
/// </summary>
public static class WorkshopBrowserScripts
{
    /// <summary>
    /// Reports <c>location.href</c> as a <see cref="WorkshopPageMessageType.UrlChanged" /> message after each
    /// <c>pushState</c>, <c>replaceState</c>, <c>popstate</c> and <c>hashchange</c>, because the web view has no
    /// URL-changed event for same-document navigation. Run after each completed navigation; it sets itself up once per
    /// document. <c>invokeCSharpAction</c> is the web view's own message function.
    /// </summary>
    public const string UrlWatcher = """
        (function () {
          if (window.__qmmUrlWatcher) { return; }
          window.__qmmUrlWatcher = true;
          function report() {
            try { invokeCSharpAction(JSON.stringify({ type: 'url', url: location.href })); } catch (e) { }
          }
          ['pushState', 'replaceState'].forEach(function (name) {
            var original = history[name];
            history[name] = function () {
              var result = original.apply(this, arguments);
              report();
              return result;
            };
          });
          window.addEventListener('popstate', report);
          window.addEventListener('hashchange', report);
        })();
        """;
}