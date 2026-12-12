using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenReadingBundledScript;

/// <summary>
/// Spec "In-page badges": the shipped <c>Assets/workshop.js</c> carries a version line, so an <c>&lt;AppData&gt;</c>
/// copy can be compared with it.
/// </summary>
public class ShouldCarryAVersion
{
    [Test]
    public async Task OnItsFirstLine()
    {
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Assets", "workshop.js"));

        await Assert.That(new WorkshopScriptVersionReader().ReadVersion(script)).IsNotNull();
    }
}