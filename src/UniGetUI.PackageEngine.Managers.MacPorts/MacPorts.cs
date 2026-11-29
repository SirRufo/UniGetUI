using System.Diagnostics;
using System.Text.RegularExpressions;
using UniGetUI.Core.Tools;
using UniGetUI.Interface.Enums;
using UniGetUI.PackageEngine.Classes.Manager;
using UniGetUI.PackageEngine.Enums;
using UniGetUI.PackageEngine.ManagerClasses.Classes;
using UniGetUI.PackageEngine.ManagerClasses.Manager;
using UniGetUI.PackageEngine.PackageClasses;

namespace UniGetUI.PackageEngine.Managers.MacPortsManager;

public partial class MacPorts : PackageManager
{
    [GeneratedRegex(@"^(\S+)\s+@(\S+)")]
    private static partial Regex SearchLineRegex();

    [GeneratedRegex(@"^\s*(\S+)\s+@(\S+)")]
    private static partial Regex InstalledLineRegex();

    [GeneratedRegex(@"^(\S+)\s+(\S+)\s+<\s+(\S+)")]
    private static partial Regex OutdatedLineRegex();

    public MacPorts()
    {
        Dependencies = [];

        Capabilities = new ManagerCapabilities
        {
            CanRunAsAdmin = true,
            CanSkipIntegrityChecks = true,
            SupportsCustomSources = false,
            SupportsProxy = ProxySupport.No,
            SupportsProxyAuth = false,
            KnowsPackageReleaseDate = PackageReleaseDateSupport.No,
        };

        var macportsSource = new ManagerSource(this, "MacPorts", new Uri("https://www.macports.org"));

        Properties = new ManagerProperties
        {
            Id = "macports",
            Name = "MacPorts",
            SetupGuide = "PACKAGE_MANAGERS.md#macports",
            Description = CoreTools.Translate(
                "The MacPorts package management system for macOS.<br>Contains: <b>Ports</b>"
            ),
            IconId = IconType.Homebrew,
            ColorIconId = "homebrew_color",
            ExecutableFriendlyName = "port",
            InstallVerb = "install",
            UpdateVerb = "upgrade",
            UninstallVerb = "uninstall",
            DefaultSource = macportsSource,
            KnownSources = [macportsSource],
        };

        DetailsHelper = new MacPortsPkgDetailsHelper(this);
        OperationHelper = new MacPortsPkgOperationHelper(this);
    }

    public override IReadOnlyList<string> FindCandidateExecutableFiles()
    {
        var candidates = new List<string>(CoreTools.WhichMultiple("port"));
        foreach (var path in new[] { "/opt/local/bin/port" })
        {
            if (File.Exists(path) && !candidates.Contains(path))
                candidates.Add(path);
        }
        return candidates;
    }

    protected override void _loadManagerExecutableFile(
        out bool found,
        out string path,
        out string callArguments)
    {
        (found, path) = GetExecutableFile();
        callArguments = "";
    }

    protected override void _loadManagerVersion(out string version)
    {
        using var p = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Status.ExecutablePath,
                Arguments = "version",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        p.Start();
        var line = p.StandardOutput.ReadLine()?.Trim() ?? "";
        version = line;
        p.StandardError.ReadToEnd();
        p.WaitForExit();
    }

    protected override IReadOnlyList<Package> FindPackages_UnSafe(string query)
    {
        using var p = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Status.ExecutablePath,
                Arguments = $"search {CoreTools.EnsureSafeQueryString(query)}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        p.StartInfo.Environment["LANG"] = "C";
        p.StartInfo.Environment["LC_ALL"] = "C";
        p.Start();

        List<string> outputLines = [];
        while (p.StandardOutput.ReadLine() is { } line)
            outputLines.Add(line);

        string error = p.StandardError.ReadToEnd();
        p.WaitForExit();

        var packages = new List<Package>();
        foreach (var line in outputLines)
        {
            var m = SearchLineRegex().Match(line);
            if (!m.Success) continue;
            packages.Add(new Package(
                CoreTools.FormatAsName(m.Groups[1].Value),
                m.Groups[1].Value,
                m.Groups[2].Value,
                DefaultSource,
                this));
        }
        return packages;
    }

    protected override IReadOnlyList<Package> GetInstalledPackages_UnSafe()
    {
        using var p = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Status.ExecutablePath,
                Arguments = "installed",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        p.StartInfo.Environment["LANG"] = "C";
        p.StartInfo.Environment["LC_ALL"] = "C";
        p.Start();

        List<string> outputLines = [];
        while (p.StandardOutput.ReadLine() is { } line)
            outputLines.Add(line);

        string error = p.StandardError.ReadToEnd();
        p.WaitForExit();

        var packages = new List<Package>();
        foreach (var line in outputLines)
        {
            var m = InstalledLineRegex().Match(line);
            if (!m.Success) continue;
            packages.Add(new Package(
                CoreTools.FormatAsName(m.Groups[1].Value),
                m.Groups[1].Value,
                m.Groups[2].Value,
                DefaultSource,
                this));
        }
        return packages;
    }

    protected override IReadOnlyList<Package> GetAvailableUpdates_UnSafe()
    {
        using var p = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Status.ExecutablePath,
                Arguments = "outdated",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        p.StartInfo.Environment["LANG"] = "C";
        p.StartInfo.Environment["LC_ALL"] = "C";
        p.Start();

        List<string> outputLines = [];
        while (p.StandardOutput.ReadLine() is { } line)
            outputLines.Add(line);

        string error = p.StandardError.ReadToEnd();
        p.WaitForExit();

        var installed = GetInstalledPackages_UnSafe();
        var packages = new List<Package>();
        foreach (var line in outputLines)
        {
            var m = OutdatedLineRegex().Match(line);
            if (!m.Success) continue;
            var id = m.Groups[1].Value;
            var newVersion = m.Groups[3].Value;
            var installedPkg = installed.FirstOrDefault(x => x.Id == id);
            var oldVersion = installedPkg?.VersionString ?? m.Groups[2].Value;
            var source = installedPkg?.Source ?? DefaultSource;
            packages.Add(new Package(CoreTools.FormatAsName(id), id, oldVersion, newVersion, source, this));
        }
        return packages;
    }
}
