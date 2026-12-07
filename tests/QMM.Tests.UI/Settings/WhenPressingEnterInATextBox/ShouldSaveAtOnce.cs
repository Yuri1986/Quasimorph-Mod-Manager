using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;

using QMM.App.Settings.Models;
using QMM.App.Settings.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.Settings.WhenPressingEnterInATextBox;

// Save is the default button and is disabled while a value doesn't parse. Enter right after fixing the value, before
// typing has paused long enough to validate, still saves: Enter validates the box first.
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ShouldSaveAtOnce : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ShouldSaveAtOnce(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    private static T Find<T>(Window window, string automationId)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task WithoutWaitingForTypingToPause()
    {
        var viewModel = _fixture.CreateSettingsWindow();
        var closed = new TaskCompletionSource();
        viewModel.CloseRequested += (_, _) => closed.TrySetResult();

        Window? window = null;
        var savingBeforeEnter = await _session.Dispatch(() =>
        {
            window = new Window { Content = new SettingsWindowView { DataContext = viewModel } };
            window.Show();
            viewModel.Sections.Single(section => section.Id == SettingsSectionId.Logging).PickCommand.Execute(null);
            window.UpdateLayout();
            var box = Find<TextBox>(window, "Setting.LogRetentionDays.Text");
            box.Focus();
            box.Text = "two weeks";
            window.UpdateLayout();

            _fixture.Debouncer.RunsAtOnce = false;
            box.Text = string.Empty;
            window.KeyTextInput("21");
            window.UpdateLayout();
            var before = Find<Button>(window, "Settings.Save").IsEffectivelyEnabled;

            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            return before;
        });
        // Saving goes through the settings store's awaits; the bound only ends a failing run.
        await closed.Task.WaitAsync(TimeSpan.FromMinutes(1));
        await _session.Dispatch(() => window!.Close());

        await Assert.That(savingBeforeEnter).IsFalse();
        await Assert.That(_fixture.ReadSettingsFile()!).Contains("21");
    }
}