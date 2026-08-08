using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace ProductionSuiteInstaller;

/// <summary>
/// Installs one plugin's release zip into OBS's per-plugin ProgramData
/// layout, replicating exactly what every plugin's own tools/install.bat
/// copies to (%PROGRAMDATA%\obs-studio\plugins\&lt;name&gt;\bin\64bit\&lt;name&gt;.dll) --
/// see the top-level README's "Conventions across the suite" and each
/// install.bat for why that path and not the flat Program Files layout.
///
/// One deliberate difference from install.bat as it stands today: this also
/// copies each plugin's data\ directory (locale files, and for
/// obs-auto-color, the .effect shader the filter loads via
/// obs_module_file("effects/autocolor.effect") at runtime -- without it the
/// filter compiles to nothing and logs an error rather than crashing, so a
/// DLL-only install would *look* installed and silently do nothing). None of
/// the six install.bat scripts in this repo currently copy data\ at all; on
/// this dev machine the data\ directories under
/// %PROGRAMDATA%\obs-studio\plugins\ appear to have been placed there some
/// other way, not by install.bat. That's a real gap in the existing tooling,
/// not something invented for this installer -- see INSTALLER.md.
/// </summary>
public sealed class PluginInstaller
{
    private readonly string _targetRoot;
    private readonly string _stateFilePath;

    public PluginInstaller(string targetRoot)
    {
        _targetRoot = targetRoot;
        _stateFilePath = Path.Combine(_targetRoot, ".production-suite-installer-state.json");
    }

    /// <summary>
    /// True if any process that looks like OBS is running. Checked once up
    /// front (before any download) so a run either fully completes or
    /// touches nothing -- never a half-updated set of plugins because OBS
    /// grabbed the DLL lock partway through. install.bat already treats a
    /// locked DLL as a clear, expected failure rather than a crash; this is
    /// the same idea, just checked earlier so it can be a clean "close OBS
    /// first" message instead of a mid-run file-in-use error.
    /// </summary>
    public static bool IsObsRunning()
    {
        foreach (var name in new[] { "obs64", "obs32", "obs" })
        {
            if (Process.GetProcessesByName(name).Length > 0)
                return true;
        }
        return false;
    }

    public PluginResult Install(PluginEntry plugin, string zipPath, string version)
    {
        try
        {
            if (!string.IsNullOrEmpty(plugin.Sha256))
            {
                var actual = Sha256File(zipPath);
                if (!actual.Equals(plugin.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    return new PluginResult(plugin.Name, PluginOutcome.Failed,
                        $"sha256 mismatch (expected {plugin.Sha256}, got {actual}) -- not installing a possibly corrupt download");
                }
            }

            var previousVersion = ReadState().GetValueOrDefault(plugin.Name);

            var pluginDir = Path.Combine(_targetRoot, plugin.Name);
            var extractDir = Path.Combine(Path.GetTempPath(), "production-suite-installer",
                plugin.Name + "-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(extractDir);
            try
            {
                ZipFile.ExtractToDirectory(zipPath, extractDir);

                // The zip's own root already mirrors the ProgramData layout
                // (bin\64bit\<name>.dll [+ data\...]) -- see the "Package
                // release assets" step in release-build.yml. So installing is
                // just: overwrite pluginDir\ with extractDir\'s contents.
                CopyDirectory(extractDir, pluginDir);
            }
            finally
            {
                TryDeleteDirectory(extractDir);
            }

            var state = ReadState();
            state[plugin.Name] = version;
            WriteState(state);

            var outcome = previousVersion is null
                ? PluginOutcome.Installed
                : previousVersion == version
                    ? PluginOutcome.AlreadyUpToDate
                    : PluginOutcome.Updated;

            var detail = outcome switch
            {
                PluginOutcome.Installed => $"installed {version}",
                PluginOutcome.Updated => $"updated {previousVersion} -> {version}",
                PluginOutcome.AlreadyUpToDate => $"already at {version}",
                _ => version,
            };
            return new PluginResult(plugin.Name, outcome, detail);
        }
        catch (IOException ex)
        {
            // Most likely OBS grabbed the DLL between the upfront check and
            // here. Same message shape as install.bat's own locked-file case.
            return new PluginResult(plugin.Name, PluginOutcome.Failed,
                $"could not write files -- if OBS is running, it likely has the old DLL locked. Close OBS and re-run. ({ex.Message})");
        }
        catch (Exception ex)
        {
            return new PluginResult(plugin.Name, PluginOutcome.Failed, ex.Message);
        }
    }

    private static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);
        foreach (var dir in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(sourceDir, dir);
            Directory.CreateDirectory(Path.Combine(destDir, rel));
        }
        foreach (var file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(sourceDir, file);
            var destFile = Path.Combine(destDir, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
            File.Copy(file, destFile, overwrite: true);
        }
    }

    private static void TryDeleteDirectory(string dir)
    {
        try { Directory.Delete(dir, recursive: true); }
        catch { /* best-effort cleanup of a temp dir; not worth failing the run over */ }
    }

    private static string Sha256File(string path)
    {
        using var sha = SHA256.Create();
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }

    private Dictionary<string, string> ReadState()
    {
        if (!File.Exists(_stateFilePath))
            return new Dictionary<string, string>();
        try
        {
            var json = File.ReadAllText(_stateFilePath);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
        }
        catch
        {
            // A corrupt/foreign state file shouldn't block installs -- worst
            // case every plugin reports "installed" instead of "updated"
            // this one time.
            return new Dictionary<string, string>();
        }
    }

    private void WriteState(Dictionary<string, string> state)
    {
        Directory.CreateDirectory(_targetRoot);
        File.WriteAllText(_stateFilePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
    }
}
