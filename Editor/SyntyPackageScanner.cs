// File Name:   SyntyPackageScanner.cs
// Author:      Kristian Junttila
// Copyright:   (C) 2026 Kristian Junttila (Mr.Amorphic)

namespace MrAmorphic.SyntyPackageManager
{
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEngine;

    internal static class SyntyPackageScanner
    {
        #region Private Methods

        private static List<SyntyPackage> BuildPackages(IEnumerable<SyntyPackageFile> pPackageFiles)
        {
            return pPackageFiles
                .GroupBy(pFile => pFile.packageId)
                .Select(pGroup =>
                {
                    var files = pGroup
                        .OrderBy(pFile => pFile.version)
                        .ToList();

                    var latest = files[^1];

                    var package = new SyntyPackage
                    {
                        id = pGroup.Key,
                        displayName = latest.displayName,
                        latestDownloaded = latest,
                    };

                    package.files.AddRange(files);

                    return package;
                })
                .OrderBy(pPackage => pPackage.displayName)
                .ToList();
        }

        [MenuItem("Tools/Mr.Amorphic/Synty Package Manager/Maintenance/Debug Scan")]
        private static void DebugScan()
        {
            var downloadDirectory = GetDownloadDirectory();

            if (!Directory.Exists(downloadDirectory))
            {
                Debug.LogError($"Synty download directory was not found:\n{downloadDirectory}");

                return;
            }

            var packageFiles = Directory.GetFiles(downloadDirectory, "*.unitypackage", SearchOption.TopDirectoryOnly);
            var parsedFiles = new List<SyntyPackageFile>();
            var failedFiles = new List<string>();

            foreach (var fullPath in packageFiles)
            {
                if (SyntyPackageFilenameParser.TryParse(fullPath, out var packageFile, out var error))
                {
                    parsedFiles.Add(packageFile);
                }
                else
                {
                    failedFiles.Add($"{Path.GetFileName(fullPath)}\n    {error}");
                }
            }

            var packages = BuildPackages(parsedFiles);
            var registry = new SyntyPackageRegistry();
            registry.ApplyTo(packages);
            LogSummary(downloadDirectory,
                packageFiles.Length,
                parsedFiles.Count,
                failedFiles,
                packages,
                registry);
        }

        private static string GetDownloadDirectory()
        {
            var settings = new SyntyPackageSettings();

            return settings.GetDownloadDirectory();
        }

        private static void LogSummary(
            string pDownloadDirectory,
            int pDiscoveredFileCount,
            int pParsedFileCount,
            IReadOnlyCollection<string> pFailedFiles,
            IReadOnlyCollection<SyntyPackage> pPackages,
            SyntyPackageRegistry pRegistry)
        {
            var unknownCount = pPackages.Count(pPackage => pPackage.Status == SyntyPackageStatus.Unknown);
            var upToDateCount = pPackages.Count(pPackage => pPackage.Status == SyntyPackageStatus.UpToDate);
            var updateAvailableCount = pPackages.Count(pPackage => pPackage.Status == SyntyPackageStatus.UpdateAvailable);
            var downloadedOlderCount = pPackages.Count(pPackage => pPackage.Status == SyntyPackageStatus.DownloadedOlder);

            Debug.Log(
                $"Synty Package Manager scan complete.\n\n" +
                $"Directory: {pDownloadDirectory}\n" +
                $"Unity packages found: {pDiscoveredFileCount}\n" +
                $"Parsed successfully: {pParsedFileCount}\n" +
                $"Failed to parse: {pFailedFiles.Count}\n" +
                $"Unique package IDs: {pPackages.Count}\n\n" +
                $"Registry: {pRegistry.RegistryPath}\n" +
                $"Registered installed packages: {pRegistry.Count}\n\n" +
                $"Unknown installed version: {unknownCount}\n" +
                $"Up to date: {upToDateCount}\n" +
                $"Updates available: {updateAvailableCount}\n" +
                $"Downloaded older than installed: {downloadedOlderCount}");

            foreach (var package in pPackages)
            {
                var installedVersion = package.hasInstalledVersion ? package.installedVersion.ToString() : "Unknown";

                Debug.Log(
                    $"{package.displayName}\n" +
                    $"    ID: {package.id}\n" +
                    $"    Installed: {installedVersion}\n" +
                    $"    Latest downloaded: {package.latestDownloaded.version}\n" +
                    $"    Status: {package.Status}\n" +
                    $"    Unity: {package.latestDownloaded.unityVersion}\n" +
                    $"    Local versions: " +
                    string.Join(", ", package.files.Select(pFile => pFile.version.ToString())));
            }

            if (pFailedFiles.Count <= 0)
            {
                return;
            }

            Debug.LogWarning("The following Synty package files could not be parsed:\n\n" + string.Join("\n\n", pFailedFiles));
        }

        [MenuItem("Tools/Mr.Amorphic/Synty Package Manager/Maintenance/Set Current Downloads As Installed Baseline")]
        private static void SetCurrentDownloadsAsInstalledBaseline()
        {
            var confirmed = EditorUtility.DisplayDialog(
                "Set Synty Installed Baseline",
                "This will mark the latest downloaded version of every detected Synty package as currently installed.\n\n" +
                "Only continue if the project actually contains these versions.\n\n" +
                "This operation creates/updates the shared installed-packages.json registry.",
                "Set Baseline",
                "Cancel");

            if (!confirmed)
            {
                return;
            }

            var downloadDirectory = GetDownloadDirectory();

            if (!Directory.Exists(downloadDirectory))
            {
                Debug.LogError($"Synty download directory was not found:\n{downloadDirectory}");

                return;
            }

            var packageFiles = Directory.GetFiles(downloadDirectory, "*.unitypackage", SearchOption.TopDirectoryOnly);
            var parsedFiles = new List<SyntyPackageFile>();

            foreach (var fullPath in packageFiles)
            {
                if (SyntyPackageFilenameParser.TryParse(fullPath, out var packageFile, out _))
                {
                    parsedFiles.Add(packageFile);
                }
            }

            var packages = BuildPackages(parsedFiles);
            var registry = new SyntyPackageRegistry();

            foreach (var package in packages)
            {
                registry.SetInstalledVersion(package, package.latestDownloaded);
            }

            Debug.Log(
                $"Synty installed baseline created.\n\n" +
                $"Packages registered: {packages.Count}\n" +
                $"Registry: {registry.RegistryPath}");
        }

        #endregion
    }
}