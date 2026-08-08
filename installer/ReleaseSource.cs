using System.Net.Http.Headers;
using System.Text.Json;

namespace ProductionSuiteInstaller;

/// <summary>
/// Where the installer gets its manifest + plugin zips from. Two
/// implementations: the real one (GitHub Releases on the public releases
/// repo, no auth needed since the repo is public) and a local-folder one used
/// for `--source &lt;dir&gt;` dry runs / offline testing without touching GitHub
/// at all. Both hand back the same shape so the rest of the installer never
/// has to know which one is in play.
/// </summary>
public interface IReleaseSource
{
    Task<Manifest> GetManifestAsync();
    Task DownloadAssetAsync(string assetName, string destinationPath);
    string Describe();
}

/// <summary>
/// Downloads the latest release from a PUBLIC GitHub repo's Releases via the
/// unauthenticated REST API. No token, no login -- that is the entire point
/// of publishing to a separate public repo instead of the private source
/// repo: anyone with this .exe can fetch a release with zero credentials.
/// </summary>
public sealed class GitHubReleaseSource : IReleaseSource
{
    private readonly string _owner;
    private readonly string _repo;
    private readonly HttpClient _http;
    private string? _latestTag;
    private Dictionary<string, string>? _assetDownloadUrls;

    public GitHubReleaseSource(string ownerSlashRepo)
    {
        var parts = ownerSlashRepo.Split('/', 2);
        if (parts.Length != 2)
            throw new ArgumentException($"expected 'owner/repo', got '{ownerSlashRepo}'");
        _owner = parts[0];
        _repo = parts[1];

        _http = new HttpClient();
        // GitHub's API requires a User-Agent on every request or it 403s.
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("production-suite-installer", "1.0"));
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
    }

    public string Describe() => $"github.com/{_owner}/{_repo} (latest release)";

    public async Task<Manifest> GetManifestAsync()
    {
        var releaseJson = await _http.GetStringAsync(
            $"https://api.github.com/repos/{_owner}/{_repo}/releases/latest");
        using var doc = JsonDocument.Parse(releaseJson);
        var root = doc.RootElement;
        _latestTag = root.GetProperty("tag_name").GetString();

        _assetDownloadUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var manifestUrl = "";
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            var name = asset.GetProperty("name").GetString() ?? "";
            var url = asset.GetProperty("browser_download_url").GetString() ?? "";
            _assetDownloadUrls[name] = url;
            if (name.Equals("manifest.json", StringComparison.OrdinalIgnoreCase))
                manifestUrl = url;
        }

        if (string.IsNullOrEmpty(manifestUrl))
            throw new InvalidOperationException(
                $"the latest release ({_latestTag}) on {_owner}/{_repo} has no manifest.json asset -- " +
                "was it published by the release-build workflow, or something else?");

        var manifestJson = await _http.GetStringAsync(manifestUrl);
        return JsonSerializer.Deserialize<Manifest>(manifestJson)
               ?? throw new InvalidOperationException("manifest.json did not parse to a valid manifest");
    }

    public async Task DownloadAssetAsync(string assetName, string destinationPath)
    {
        if (_assetDownloadUrls is null || !_assetDownloadUrls.TryGetValue(assetName, out var url))
            throw new InvalidOperationException(
                $"asset '{assetName}' was not found on release {_latestTag} -- call GetManifestAsync() first, or the release is missing this file");

        await using var stream = await _http.GetStreamAsync(url);
        await using var file = File.Create(destinationPath);
        await stream.CopyToAsync(file);
    }
}

/// <summary>
/// Reads manifest.json + zips from a local folder instead of GitHub. Used by
/// `--source &lt;dir&gt;` for testing the install/copy logic without a live
/// release, and by the "designed but not verified against a real release"
/// caveat in INSTALLER.md -- this is what was actually used to verify the
/// extract-and-copy path in this repo, since no real GitHub release exists
/// yet.
/// </summary>
public sealed class LocalReleaseSource : IReleaseSource
{
    private readonly string _dir;

    public LocalReleaseSource(string dir) => _dir = dir;

    public string Describe() => $"local folder: {_dir}";

    public Task<Manifest> GetManifestAsync()
    {
        var manifestPath = Path.Combine(_dir, "manifest.json");
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException($"no manifest.json in {_dir}");
        var json = File.ReadAllText(manifestPath);
        var manifest = JsonSerializer.Deserialize<Manifest>(json)
                        ?? throw new InvalidOperationException("manifest.json did not parse");
        return Task.FromResult(manifest);
    }

    public Task DownloadAssetAsync(string assetName, string destinationPath)
    {
        var src = Path.Combine(_dir, assetName);
        if (!File.Exists(src))
            throw new FileNotFoundException($"asset '{assetName}' not found in {_dir}");
        File.Copy(src, destinationPath, overwrite: true);
        return Task.CompletedTask;
    }
}
