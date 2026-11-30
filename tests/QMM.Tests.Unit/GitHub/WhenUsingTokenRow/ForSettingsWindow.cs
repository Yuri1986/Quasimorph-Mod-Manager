using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.GitHub.ViewModels;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenUsingTokenRow;

public class ForSettingsWindow
{
    private readonly FakeGitHubTokenStore _store = new();
    private readonly RecordingDialogService _dialogs = new();

    private GitHubTokenViewModel Create() => new(_store, _dialogs, NullLogger<GitHubTokenViewModel>.Instance);

    [Test]
    public async Task ItShowsOnlySetOrNotSet()
    {
        await Assert.That(Create().Status).IsEqualTo("Not set");
        _store.Token = "abc";
        await Assert.That(Create().Status).IsEqualTo("Set");
    }

    [Test]
    public async Task SetToken_StoresTheTypedToken_AndEmptiesTheBox()
    {
        var row = Create();
        await Assert.That(row.SetCommand.CanExecute(null)).IsFalse();
        row.NewToken = "ghp_new";

        await row.SetCommand.ExecuteAsync(null);

        await Assert.That(_store.Token).IsEqualTo("ghp_new");
        await Assert.That(row.NewToken).IsEmpty();
        await Assert.That(row.Status).IsEqualTo("Set");
        await Assert.That(row.ClearCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task ClearToken_DeletesIt()
    {
        _store.Token = "abc";
        var row = Create();

        await row.ClearCommand.ExecuteAsync(null);

        await Assert.That(_store.Token).IsNull();
        await Assert.That(row.Status).IsEqualTo("Not set");
        await Assert.That(row.ClearCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task AFailedChange_IsShownInAnError()
    {
        _store.Failure = new IOException("Disk full");
        var row = Create();
        row.NewToken = "abc";

        await row.SetCommand.ExecuteAsync(null);

        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo(GitHubTokenViewModel.ErrorTitle);
        await Assert.That(row.Status).IsEqualTo("Not set");
    }
}