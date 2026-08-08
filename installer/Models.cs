using System.Text.Json.Serialization;

namespace ProductionSuiteInstaller;

/// <summary>
/// Mirrors the manifest.json produced by .github/workflows/release-build.yml's
/// "Package release assets" step. Keep these two in sync -- there is no shared
/// schema file between them, just this comment.
/// </summary>
public sealed class Manifest
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("builtAt")]
    public string BuiltAt { get; set; } = "";

    [JsonPropertyName("obsVersion")]
    public string ObsVersion { get; set; } = "";

    [JsonPropertyName("plugins")]
    public List<PluginEntry> Plugins { get; set; } = new();
}

public sealed class PluginEntry
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("asset")]
    public string Asset { get; set; } = "";

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = "";

    /// <summary>
    /// Optional. Set by CI for plugins that install cleanly but need something
    /// outside this installer's control to actually do anything (casterview
    /// needs the third-party "Source Clone" plugin). Always surfaced to the
    /// user when present -- never install it silently and call it done.
    /// </summary>
    [JsonPropertyName("note")]
    public string? Note { get; set; }
}

public enum PluginOutcome
{
    Installed,
    Updated,
    AlreadyUpToDate,
    Failed,
}

public sealed record PluginResult(string Name, PluginOutcome Outcome, string Detail);
