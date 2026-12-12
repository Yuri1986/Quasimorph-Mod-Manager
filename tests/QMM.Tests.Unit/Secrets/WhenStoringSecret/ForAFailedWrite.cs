namespace QMM.Tests.Unit.Secrets.WhenStoringSecret;

/// <summary>
/// A write that fails part-way leaves the secret stored before untouched, and no temporary file behind.
/// </summary>
public sealed class ForAFailedWrite : FileSecretStoreTestBase
{
    [Test]
    public async Task KeepsTheOldSecret()
    {
        Store.Set(SecretName, "old value");
        Store.FailWrites = true;

        await Assert.That(() => Store.Set(SecretName, "new value")).Throws<IOException>();

        await Assert.That(Store.Get(SecretName)).IsEqualTo("old value");
    }

    [Test]
    public async Task LeavesNoTemporaryFile()
    {
        Store.Set(SecretName, "old value");
        Store.FailWrites = true;

        await Assert.That(() => Store.Set(SecretName, "new value")).Throws<IOException>();

        // Only the secret itself is left in the folder.
        await Assert.That(FileSystem.Directory.EnumerateFiles(FileSystem.Path.GetDirectoryName(SecretFile)!)).IsEquivalentTo([SecretFile]);
    }

    [Test]
    public async Task ThrowsTheWritesOwnError_WhenItsTemporaryFileCantBeDeletedEither()
    {
        Store.FailWrites = true;
        FileSystem.DeleteFault = _ => new InvalidOperationException("The temporary file can't be deleted.");

        var thrown = await Assert.That(() => Store.Set(SecretName, "new value")).Throws<IOException>();

        await Assert.That(thrown!.Message).IsEqualTo("There is not enough space on the disk.");
    }
}