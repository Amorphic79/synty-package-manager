// File Name:   SyntyPackageSettings.cs
// Author:      Kristian Junttila
// Copyright:   (C) 2026 Kristian Junttila (Mr.Amorphic)

namespace MrAmorphic.SyntyPackageManager
{
    using System;
    using System.IO;
    using UnityEngine;

    internal enum SyntyDownloadPathMode
    {
        Relative,
        Absolute,
    }

    internal sealed class SyntyPackageSettings
    {
        #region Constants and Fields

        private const int CURRENT_SCHEMA_VERSION = 1;
        internal string downloadPath;
        internal SyntyDownloadPathMode downloadPathMode;
        private readonly string settingsPath;

        #endregion

        #region Constructors and Destructors

        internal SyntyPackageSettings()
        {
            this.settingsPath = GetSettingsPath();
            this.Load();
        }

        #endregion

        #region Public Methods

        internal string GetDownloadDirectory()
        {
            if (string.IsNullOrWhiteSpace(this.downloadPath))
            {
                return string.Empty;
            }

            if (this.downloadPathMode == SyntyDownloadPathMode.Absolute)
            {
                return Path.GetFullPath(this.downloadPath);
            }

            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

            return Path.GetFullPath(Path.Combine(projectRoot, this.downloadPath));
        }

        internal void Save()
        {
            var directory = Path.GetDirectoryName(this.settingsPath);

            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new InvalidOperationException("Could not determine Synty Package Manager settings directory.");
            }

            Directory.CreateDirectory(directory);

            var data = new SettingsData
            {
                schemaVersion = CURRENT_SCHEMA_VERSION,
                downloadPathMode = this.downloadPathMode,
                downloadPath = this.downloadPath,
            };

            var json = JsonUtility.ToJson(data, true);
            var temporaryPath = this.settingsPath + ".tmp";
            var backupPath = this.settingsPath + ".bak";

            File.WriteAllText(temporaryPath, json);

            if (File.Exists(this.settingsPath))
            {
                File.Copy(this.settingsPath, backupPath, true);
            }

            File.Copy(temporaryPath, this.settingsPath, true);
            File.Delete(temporaryPath);
        }

        #endregion

        #region Private Methods

        private static string GetSettingsPath()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

            return Path.Combine(projectRoot, "MrAmorphic", "SyntyPackageManager", "settings.json");
        }

        private void Load()
        {
            if (!File.Exists(this.settingsPath))
            {
                this.SetDefaults();
                return;
            }

            try
            {
                var json = File.ReadAllText(this.settingsPath);
                var data = JsonUtility.FromJson<SettingsData>(json);

                if (data == null)
                {
                    this.SetDefaults();
                    return;
                }

                this.downloadPathMode = data.downloadPathMode;
                this.downloadPath = string.IsNullOrWhiteSpace(data.downloadPath) ? "../../Assets/Synty" : data.downloadPath;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"Failed to load Synty Package Manager settings:\n" +
                    $"{this.settingsPath}\n\n" +
                    exception);

                this.SetDefaults();
            }
        }

        private void SetDefaults()
        {
            this.downloadPathMode = SyntyDownloadPathMode.Relative;
            this.downloadPath = "../../Assets/Synty";
        }

        #endregion

        #region Nested Types

        [Serializable]
        private sealed class SettingsData
        {
            #region Serialized Fields

            public int schemaVersion;
            public SyntyDownloadPathMode downloadPathMode;
            public string downloadPath;

            #endregion
        }

        #endregion
    }
}