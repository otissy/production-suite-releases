namespace ProductionSuiteInstaller;

/// <summary>
/// Single-action updater: run the .exe, it checks the public releases repo
/// for the latest build of all six plugins, downloads and installs whichever
/// are missing or out of date, and reports what it did. No flags needed for
/// the normal case -- see INSTALLER.md for what this covers and does not.
///
/// This is a deliberately small, dependency-free console app (no packaging
/// framework, no installer SDK) rather than anything heavier, per the
/// project's own convention of picking the plainest thing that works. It is
/// NOT a background service and does not run itself automatically -- it only
/// does anything when someone runs it.
/// </summary>
internal static class Program
{
    private const string DefaultReleasesRepo = "otissy/production-suite-releases";

    private static async Task<int> Main(string[] args)
    {
        string? sourceOverride = null;
        string? targetOverride = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--source" when i + 1 < args.Length:
                    sourceOverride = args[++i];
                    break;
                case "--target" when i + 1 < args.Length:
                    targetOverride = args[++i];
                    break;
                case "--help" or "-h":
                    PrintHelp();
                    return 0;
                default:
                    Console.Error.WriteLine($"unrecognised argument: {args[i]} (--help for usage)");
                    return 2;
            }
        }

        Console.WriteLine("Production Suite installer");
        Console.WriteLine("===========================");

        if (PluginInstaller.IsObsRunning())
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine("OBS is currently running. Close it first and run this again.");
            Console.Error.WriteLine("(Nothing was downloaded or changed -- this check runs before anything else,");
            Console.Error.WriteLine(" so a run either fully updates every plugin or touches nothing at all.)");
            return 1;
        }

        var targetRoot = targetOverride ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "obs-studio", "plugins");

        IReleaseSource source = sourceOverride is not null
            ? new LocalReleaseSource(sourceOverride)
            : new GitHubReleaseSource(DefaultReleasesRepo);

        Console.WriteLine($"Checking {source.Describe()} ...");

        Manifest manifest;
        try
        {
            manifest = await source.GetManifestAsync();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine($"Could not reach the releases source: {ex.Message}");
            Console.Error.WriteLine("Nothing was installed or changed.");
            return 2;
        }

        Console.WriteLine($"Latest version: {manifest.Version} (OBS {manifest.ObsVersion}, built {manifest.BuiltAt})");
        Console.WriteLine($"Installing to: {targetRoot}");
        Console.WriteLine();

        var installer = new PluginInstaller(targetRoot);
        var results = new List<PluginResult>();

        foreach (var plugin in manifest.Plugins)
        {
            Console.Write($"  {plugin.Name} ... ");
            string zipPath;
            try
            {
                zipPath = Path.Combine(Path.GetTempPath(), $"{plugin.Name}-{Guid.NewGuid():N}.zip");
                await source.DownloadAssetAsync(plugin.Asset, zipPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAILED");
                results.Add(new PluginResult(plugin.Name, PluginOutcome.Failed, $"download failed: {ex.Message}"));
                continue;
            }

            var result = installer.Install(plugin, zipPath, manifest.Version);
            results.Add(result);
            Console.WriteLine(FormatOutcome(result));

            if (!string.IsNullOrEmpty(plugin.Note))
                Console.WriteLine($"      note: {plugin.Note}");

            try { File.Delete(zipPath); } catch { /* best effort */ }
        }

        Console.WriteLine();
        Console.WriteLine("Summary");
        Console.WriteLine("-------");
        foreach (var r in results)
            Console.WriteLine($"  {r.Name,-20} {r.Outcome,-16} {r.Detail}");

        var failures = results.Count(r => r.Outcome == PluginOutcome.Failed);
        if (failures > 0)
        {
            Console.WriteLine();
            Console.WriteLine($"{failures} of {results.Count} plugin(s) failed to install -- see above. Everything else succeeded.");
            return 3;
        }

        Console.WriteLine();
        Console.WriteLine("Done. Restart OBS for changes to take effect.");
        return 0;
    }

    private static string FormatOutcome(PluginResult r) => r.Outcome switch
    {
        PluginOutcome.Installed => $"installed ({r.Detail})",
        PluginOutcome.Updated => $"updated ({r.Detail})",
        PluginOutcome.AlreadyUpToDate => "already up to date",
        PluginOutcome.Failed => $"FAILED -- {r.Detail}",
        _ => r.Detail,
    };

    private static void PrintHelp()
    {
        Console.WriteLine("""
            Production Suite installer

            Usage:
              production-suite-installer.exe

            Downloads the latest build of all six OBS plugins from the public
            releases repo and installs/updates them under
            %PROGRAMDATA%\obs-studio\plugins\<name>\. Run it, wait for it to
            finish, restart OBS. Nothing else needed.

            Options (not needed for normal use):
              --source <dir>    read manifest.json + plugin zips from a local
                                 folder instead of GitHub (offline/dry-run testing)
              --target <dir>    install to <dir> instead of the real
                                 %PROGRAMDATA%\obs-studio\plugins (testing only --
                                 OBS will not find plugins installed anywhere else)
              --help            this text
            """);
    }
}
