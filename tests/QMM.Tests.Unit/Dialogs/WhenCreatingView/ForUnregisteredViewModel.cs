using QMM.App.Dialogs.Services;

namespace QMM.Tests.Unit.Dialogs.WhenCreatingView;

public class ForUnregisteredViewModel
{
    [Test]
    public async Task ThrowsNamingTheViewModel()
    {
        var factory = new ViewFactory([]);

        await Assert.That(() => factory.Create(new ForUnregisteredViewModel()))
            .Throws<InvalidOperationException>()
            .WithMessageContaining(nameof(ForUnregisteredViewModel));
    }
}