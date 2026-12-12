using Avalonia.Controls;

using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenSelectingMod;

/// <summary>
/// The details panel's Author line: a link when the author has a page, which opens it; plain "Unknown" otherwise.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheAuthor
{
    private static readonly Uri Profile = new("https://steamcommunity.com/profiles/76561197960287930");

    private readonly HeadlessSession _session;
    private readonly LibraryFixture _fixture = new();

    public ShouldShowTheAuthor(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task AsALinkThatOpensTheirPage()
    {
        var (linkVisible, linkText, plainVisible, opened) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder().UseLibrary(
                LibraryFixture.Snapshot([_fixture.Mod("3348894966 W", "W", new WorkshopModSource(3348894966))]));
            builder.Authors.Respond = (_, _) => Task.FromResult<ModAuthor?>(new ModAuthor("Rabscuttle", Profile));
            var library = await LibraryWindow.ShowAsync(builder);
            var viewModel = library.ViewModel.Library;

            viewModel.Inactive.Select([viewModel.Mods.Single()]);
            await viewModel.Details.AuthorLoading;
            LibraryWindow.Settle(library.Window);

            var link = library.Find<HyperlinkButton>("Details.AuthorLink");
            link.Command!.Execute(null);
            var result = (
                link.IsEffectivelyVisible,
                (link.Content as TextBlock)?.Text,
                library.Find<TextBlock>("Details.Author").IsEffectivelyVisible,
                builder.Pages.Opened.ToList());
            library.Window.Close();
            return result;
        });

        await Assert.That(linkVisible).IsTrue();
        await Assert.That(linkText).IsEqualTo("Rabscuttle");
        await Assert.That(plainVisible).IsFalse();
        await Assert.That(opened).IsEquivalentTo([Profile]);
    }

    [Test]
    public async Task AsPlainUnknownWithoutAnAuthor()
    {
        var (plainVisible, plainText, linkVisible) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder().UseLibrary(LibraryFixture.Snapshot([_fixture.Mod("M", "M")]));
            var library = await LibraryWindow.ShowAsync(builder);
            var viewModel = library.ViewModel.Library;

            viewModel.Inactive.Select([viewModel.Mods.Single()]);
            await viewModel.Details.AuthorLoading;
            LibraryWindow.Settle(library.Window);

            var plain = library.Find<TextBlock>("Details.Author");
            var result = (
                plain.IsEffectivelyVisible,
                plain.Text,
                library.Find<HyperlinkButton>("Details.AuthorLink").IsEffectivelyVisible);
            library.Window.Close();
            return result;
        });

        await Assert.That(plainVisible).IsTrue();
        await Assert.That(plainText).IsEqualTo("Unknown");
        await Assert.That(linkVisible).IsFalse();
    }
}