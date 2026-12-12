using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenCreatingRows;

/// <summary>
/// Spec "Library view": a mod installed during this run shows "New" until it is selected.
/// </summary>
public class ForNewBadge : RowFactoryTestBase
{
    [Test]
    public async Task AModInstalledDuringThisRun_IsNew()
    {
        var factory = CreateFactory();

        var row = factory.Create(InstalledAt("Mod", FakeClock.DefaultStart.AddMinutes(1)), new IdleModRowActions());

        await Assert.That(row.IsNew).IsTrue();
    }

    [Test]
    public async Task AModInstalledBeforeThisRun_IsNotNew()
    {
        var factory = CreateFactory();

        var row = factory.Create(InstalledAt("Mod", FakeClock.DefaultStart.AddMinutes(-1)), new IdleModRowActions());

        await Assert.That(row.IsNew).IsFalse();
    }

    [Test]
    public async Task AModWithoutState_IsNotNew()
    {
        var factory = CreateFactory();

        var row = factory.Create(Fixture.Mod("Mod", "Mod"), new IdleModRowActions());

        await Assert.That(row.IsNew).IsFalse();
    }

    [Test]
    public async Task ASelectedRow_LosesItsBadge_AndTheNextRowOfItsFolderHasNone()
    {
        var factory = CreateFactory();
        var mod = InstalledAt("Mod", FakeClock.DefaultStart.AddMinutes(1));
        var row = factory.Create(mod, new IdleModRowActions());

        factory.MarkSeen(row);

        await Assert.That(row.IsNew).IsFalse();
        await Assert.That(factory.Create(mod, new IdleModRowActions()).IsNew).IsFalse();
        await Assert.That(factory.Create(InstalledAt("Other", FakeClock.DefaultStart.AddMinutes(1)), new IdleModRowActions()).IsNew)
            .IsTrue();
    }

    [Test]
    public async Task TheRunStartsWhenTheFactoryIsCreated()
    {
        var factory = CreateFactory();
        Clock.Advance(TimeSpan.FromHours(1));

        var row = factory.Create(InstalledAt("Mod", FakeClock.DefaultStart.AddMinutes(1)), new IdleModRowActions());

        await Assert.That(row.IsNew).IsTrue();
    }
}