using QMM.Core;

namespace QMM.Tests.Unit.Product.WhenReadingProductInfo;

public class ShouldNameTheUpdateRepository
{
    [Test]
    public async Task AsOwnerSlashRepo()
    {
        var parts = ProductInfo.UpdateRepository.Split('/');

        await Assert.That(parts).Count().IsEqualTo(2);
        await Assert.That(parts[0]).IsEqualTo("Yuri1986");
    }
}