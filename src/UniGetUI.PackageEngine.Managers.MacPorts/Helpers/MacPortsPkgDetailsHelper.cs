using System.Diagnostics;
using UniGetUI.Core.IconEngine;
using UniGetUI.PackageEngine.Classes.Manager.BaseProviders;
using UniGetUI.PackageEngine.Enums;
using UniGetUI.PackageEngine.Interfaces;
using UniGetUI.PackageEngine.ManagerClasses.Classes;

namespace UniGetUI.PackageEngine.Managers.MacPortsManager;

internal sealed class MacPortsPkgDetailsHelper : BasePkgDetailsHelper
{
    public MacPortsPkgDetailsHelper(MacPorts manager)
        : base(manager) { }

    protected override void GetDetails_UnSafe(IPackageDetails details)
    {
        using var p = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Manager.Status.ExecutablePath,
                Arguments = $"info {details.Package.Id}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        p.StartInfo.Environment["LANG"] = "C";
        p.StartInfo.Environment["LC_ALL"] = "C";

        Manager.TaskLogger.CreateNew(LoggableTaskType.LoadPackageDetails, p);
        p.Start();

        while (p.StandardOutput.ReadLine() is { } line)
        {
            var colonIdx = line.IndexOf(':', StringComparison.Ordinal);
            if (colonIdx <= 0) continue;

            var key = line[..colonIdx].Trim().ToLowerInvariant();
            var value = line[(colonIdx + 1)..].Trim();

            switch (key)
            {
                case "description":
                    details.Description = value;
                    break;
                case "homepage":
                    if (Uri.TryCreate(value, UriKind.Absolute, out var homepage))
                        details.HomepageUrl = homepage;
                    break;
                case "maintainers":
                    details.Publisher = value;
                    break;
            }
        }

        p.StandardError.ReadToEnd();
        p.WaitForExit();
    }

    protected override CacheableIcon? GetIcon_UnSafe(IPackage package)
        => null;

    protected override IReadOnlyList<Uri> GetScreenshots_UnSafe(IPackage package)
        => Array.Empty<Uri>();

    protected override string? GetInstallLocation_UnSafe(IPackage package)
        => null;

    protected override IReadOnlyList<string> GetInstallableVersions_UnSafe(IPackage package)
        => Array.Empty<string>();
}
