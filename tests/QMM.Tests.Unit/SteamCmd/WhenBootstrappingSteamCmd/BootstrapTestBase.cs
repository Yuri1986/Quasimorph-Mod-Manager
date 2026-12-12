using System.Net;

using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.SteamCmd.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenBootstrappingSteamCmd;

/// <summary>
/// Serves a small SteamCMD-like <c>.tar.gz</c> and records the progress reported.
/// </summary>
public abstract class BootstrapTestBase : SteamCmdTestBase
{
    protected List<SteamCmdBootstrapProgress> Reported { get; } = [];

    protected void ServeArchive(byte[] archive) =>
        Http = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(archive) { Headers = { ContentLength = archive.Length } },
        });

    protected static byte[] SteamCmdLikeArchive() => new TestArchiveBuilder()
        .File("steamcmd.sh", "#!/bin/bash", executable: true)
        .File("linux32/")
        .File("linux32/steamcmd", "ELF", executable: true)
        .File("linux32/libstdc++.so.6", "lib")
        .ToTarGz();

    protected Task<SteamCmdBootstrapResult> BootstrapAsync(string? folder = null) =>
        CreateBootstrapper().BootstrapAsync(folder ?? Folder, new SynchronousProgress<SteamCmdBootstrapProgress>(Reported.Add), CancellationToken.None);
}