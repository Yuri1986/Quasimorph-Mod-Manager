using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

using QMM.Core.GitHub.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// A local stand-in for GitHub's REST API and its file host, which QMM uses through the test-only
/// <c>--github-api &lt;url&gt;</c>: it answers <c>repos/&lt;owner&gt;/&lt;repo&gt;/releases/latest</c> and
/// <c>.../releases/tags/&lt;tag&gt;</c> from the releases a scenario publishes, and serves their archives and source
/// archives. Nothing goes to the real GitHub, so the GitHub scenarios need no network and spend no rate limit.
/// </summary>
public sealed class FakeGitHubServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly ConcurrentDictionary<string, List<GitHubRelease>> _releases = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte[]> _files = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> _requests = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _serving;

    /// <summary>
    /// Starts listening on a free port of this machine's loopback address.
    /// </summary>
    public FakeGitHubServer()
    {
        int port;
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        Address = new Uri($"http://localhost:{port}/");
        _listener.Prefixes.Add(Address.AbsoluteUri);
        _listener.Start();
        _serving = Task.Run(ServeAsync);
    }

    /// <summary>
    /// The address to pass as <c>--github-api</c>.
    /// </summary>
    public Uri Address { get; }

    /// <summary>
    /// The paths QMM asked for, in order.
    /// </summary>
    public IReadOnlyList<string> Requests => [.. _requests];

    /// <summary>
    /// Publishes a release of <paramref name="repository" /> (<c>owner/repo</c>) as its newest one, with an archive per
    /// entry of <paramref name="assets" /> and a source archive (<c>zipball_url</c>).
    /// </summary>
    /// <param name="repository">The repository, <c>owner/repo</c>.</param>
    /// <param name="tag">The release's tag.</param>
    /// <param name="publishedAt">When it was published; a later release needs a later time to count as an update.</param>
    /// <param name="assets">Each archive's file name and content.</param>
    /// <param name="zipball">The source archive's content; an empty zip when <see langword="null" />.</param>
    public void Publish(string repository, string tag, DateTimeOffset publishedAt, IReadOnlyDictionary<string, byte[]> assets, byte[]? zipball = null)
    {
        ArgumentNullException.ThrowIfNull(assets);
        var assetList = new List<GitHubReleaseAsset>();
        foreach (var (name, content) in assets)
        {
            var path = $"download/{repository}/{tag}/{name}";
            _files[path] = content;
            assetList.Add(new GitHubReleaseAsset(name, new Uri(Address, path), content.LongLength));
        }

        var zipballPath = $"zipball/{repository}/{tag}";
        _files[zipballPath] = zipball ?? Zip(new Dictionary<string, string>());
        var release = new GitHubRelease(
            tag,
            $"Release {tag}",
            Draft: false,
            Prerelease: false,
            publishedAt,
            new Uri($"https://github.com/{repository}/releases/tag/{tag}"),
            new Uri(Address, zipballPath),
            assetList);
        _releases.AddOrUpdate(repository, _ => [release], (_, list) => [.. list, release]);
    }

    /// <summary>
    /// A zip that holds the given files (path inside the archive, text content).
    /// </summary>
    public static byte[] Zip(IReadOnlyDictionary<string, string> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (path, content) in files)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open());
                writer.Write(content);
            }
        }

        return memory.ToArray();
    }

    /// <summary>
    /// A zip of one mod folder: its <c>modmanifest.json</c> and a <c>version.txt</c> that says which release it is.
    /// </summary>
    public static byte[] ModZip(string folder, string uniqueModName, string version) => Zip(new Dictionary<string, string>
    {
        [$"{folder}/modmanifest.json"] = $$"""{ "UniqueModName": "{{uniqueModName}}", "Assemblies": [] }""",
        [$"{folder}/version.txt"] = version,
    });

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
        _listener.Close();
        try
        {
            _serving.Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException)
        {
            // The listener was closed under a pending request.
        }

        _stop.Dispose();
    }

    private async Task ServeAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            try
            {
                Answer(context);
            }
            catch (Exception exception) when (exception is HttpListenerException or IOException)
            {
                // QMM gave up on the request.
            }
        }
    }

    private void Answer(HttpListenerContext context)
    {
        var path = context.Request.Url!.AbsolutePath.TrimStart('/');
        _requests.Enqueue(path);
        var response = context.Response;
        var (status, body, type) = Route(path);
        response.StatusCode = (int)status;
        response.ContentType = type;
        response.ContentLength64 = body.LongLength;
        response.OutputStream.Write(body);
        response.Close();
    }

    private (HttpStatusCode Status, byte[] Body, string Type) Route(string path)
    {
        if (_files.TryGetValue(path, out var file))
        {
            return (HttpStatusCode.OK, file, "application/octet-stream");
        }

        // repos/<owner>/<repo>/releases/latest, repos/<owner>/<repo>/releases/tags/<tag>, repos/<owner>/<repo>/releases
        var parts = path.Split('/');
        if (parts.Length >= 4 && parts[0] == "repos" && parts[3] == "releases"
            && _releases.TryGetValue($"{parts[1]}/{parts[2]}", out var releases))
        {
            var found = parts.Length switch
            {
                4 => (object)releases.AsEnumerable().Reverse().ToList(),
                5 when parts[4] == "latest" => releases[^1],
                6 when parts[4] == "tags" => releases.LastOrDefault(release => release.TagName == Uri.UnescapeDataString(parts[5])),
                _ => null,
            };
            if (found is not null)
            {
                return (HttpStatusCode.OK, JsonSerializer.SerializeToUtf8Bytes(found), "application/json");
            }
        }

        return (HttpStatusCode.NotFound, Encoding.UTF8.GetBytes("""{ "message": "Not Found" }"""), "application/json");
    }
}