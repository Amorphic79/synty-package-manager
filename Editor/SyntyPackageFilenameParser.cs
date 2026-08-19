// File Name:   SyntyPackageFilenameParser.cs
// Author:      Kristian Junttila
// Copyright:   (C) 2026 Kristian Junttila (Mr.Amorphic)

namespace MrAmorphic.SyntyPackageManager
{
    using System;
    using System.IO;
    using System.Text.RegularExpressions;

    internal static class SyntyPackageFilenameParser
    {
        #region Constants and Fields

        private static readonly Regex FALLBACK_PATTERN = new (@"^(?<name>.+?)_(?<unity>\d{4}(?:_\d+)?)_v(?<version>[0-9._]+)\.unitypackage$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex STANDARD_PATTERN = new (@"^(?<name>.+?)_Unity_(?<unity>\d{4}(?:_\d+)?)_v(?<version>[0-9._]+)\.unitypackage$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        #endregion

        #region Public Methods

        internal static bool TryParse(string pFullPath, out SyntyPackageFile pPackageFile, out string pError)
        {
            pPackageFile = null;
            pError = null;

            if (string.IsNullOrWhiteSpace(pFullPath))
            {
                pError = "Path is empty.";
                return false;
            }

            var fileName = Path.GetFileName(pFullPath);

            if (!fileName.EndsWith(".unitypackage", StringComparison.OrdinalIgnoreCase))
            {
                pError = "Not a .unitypackage file.";
                return false;
            }

            var match = STANDARD_PATTERN.Match(fileName);

            if (!match.Success)
            {
                match = FALLBACK_PATTERN.Match(fileName);
            }

            if (!match.Success)
            {
                pError = $"Unsupported filename format: {fileName}";
                return false;
            }

            var rawName = match.Groups["name"].Value;
            var rawUnityVersion = match.Groups["unity"].Value;
            var rawVersion = match.Groups["version"].Value;

            if (!TryParseVersion(rawVersion, out var version))
            {
                pError = $"Could not parse version '{rawVersion}' from {fileName}.";
                return false;
            }

            var packageId = NormalizePackageId(rawName);
            var displayName = CreateDisplayName(packageId);

            pPackageFile = new SyntyPackageFile
            {
                fileName = fileName,
                fullPath = pFullPath,
                packageId = packageId,
                displayName = displayName,
                unityVersion = NormalizeUnityVersion(rawUnityVersion),
                version = version,
            };

            return true;
        }

        #endregion

        #region Private Methods

        private static string CreateDisplayName(string pPackageId)
        {
            return pPackageId.Replace('_', ' ');
        }

        private static string NormalizePackageId(string pRawName)
        {
            var normalized = pRawName.Trim('_');

            return normalized switch
            {
                "POLYGON_Bow_Crossbow" => "POLYGON_BowAndCrossbow",
                "SIMPLE_Cars_Unity_Project" => "SIMPLE_Cars",
                _ => normalized,
            };
        }

        private static string NormalizeUnityVersion(string pRawUnityVersion)
        {
            return pRawUnityVersion.Replace('_', '.');
        }

        private static bool TryParseVersion(string pRawVersion, out SyntyVersion pVersion)
        {
            return SyntyVersion.TryParse(pRawVersion, out pVersion);
        }

        #endregion
    }
}