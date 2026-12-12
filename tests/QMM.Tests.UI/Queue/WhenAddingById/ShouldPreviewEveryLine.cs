using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Models;
using QMM.App.Queue.ViewModels;
using QMM.App.Queue.Views;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Queue.WhenAddingById;

/// <summary>
/// Spec "Adding mods", by link or ID: one box for several lines, each previewed as it was read.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldPreviewEveryLine
{
    private readonly HeadlessSession _session;

    public ShouldPreviewEveryLine(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task AndReturnTheTypedLines()
    {
        var (title, rejections, result) = await _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(AddByIdViewModel), () => new AddByIdView()));

            var adding = host.Dialogs.ShowDialogAsync(new AddByIdViewModel(new ModInputClassifier(new WorkshopUrls(new QueryStringReader()), new GitHubUrls())));
            var dialog = host.ShownDialog();
            var add = host.Find<Button>("AddById.Add");
            var enabledBefore = add.IsEffectivelyEnabled;
            host.Find<TextBox>("AddById.Input").Text = "3348894966\nnot an id";
            Dispatcher.UIThread.RunJobs();
            var lines = host.Find<ItemsControl>("AddById.Preview").GetVisualDescendants().OfType<TextBlock>()
                .Select(text => text.Text ?? string.Empty)
                .ToList();
            if (enabledBefore || !add.IsEffectivelyEnabled)
            {
                throw new InvalidOperationException("Add should be enabled only once a line can be added.");
            }

            add.Command!.Execute(add.CommandParameter);
            var typed = await adding;
            var dialogTitle = dialog.Title;
            host.Close();
            return (dialogTitle, lines, typed);
        });

        await Assert.That(title).IsEqualTo("Add by link or ID");
        await Assert.That(rejections).IsEquivalentTo(
            ["Workshop 3348894966", AddByIdViewModel.WorkshopNote, "not an id", $"Skipped: {ModInputClassifier.UnknownReason}"]);
        await Assert.That(result!.Select(input => input.Kind)).IsEquivalentTo([ModInputKind.Workshop, ModInputKind.Rejected]);
    }
}