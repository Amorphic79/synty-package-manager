// File Name:   SyntyPackageRegistry.cs
// Author:      Kristian Junttila
// Copyright:   (C) 2026 Kristian Junttila (Mr.Amorphic)

namespace MrAmorphic.SyntyPackageManager
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using UnityEngine;

    internal sealed class SyntyPackageRegistry
    {
        #region Constants and Fields

        private const int CURRENT_SCHEMA_VERSION = 1;
        private readonly string registryPath;
        private RegistryData data;

        #endregion

        #region Constructors and Destructors

        internal SyntyPackageRegistry()
        {
            this.registryPath = GetRegistryPath();
            this.Load();
        }

        #endregion

        #region Public Methods

        internal void ApplyTo(IEnumerable<SyntyPackage> pPackages)
        {
            foreach (var package in pPackages)
            {
                if (this.TryGetInstalledVersion(package.id, out var version))
                {
                    package.hasInstalledVersion = true;
                    package.installedVersion = version;
                }
                else
                {
                    package.hasInstalledVersion = false;
                    package.installedVersion = default;
                }
            }
        }

        internal void SetInstalledVersion(SyntyPackage pPackage, SyntyPackageFile pImportedFile)
        {
            if (pPackage == null)
            {
                throw new ArgumentNullException(nameof(pPackage));
            }

            if (pImportedFile == null)
            {
                throw new ArgumentNullException(nameof(pImportedFile));
            }

            var entry = this.data.packages.FirstOrDefault(pItem => string.Equals(pItem.id, pPackage.id, StringComparison.Ordinal));

            if (entry == null)
            {
                entry = new RegistryEntry
                {
                    id = pPackage.id,
                };

                this.data.packages.Add(entry);
            }

            entry.displayName = pPackage.displayName;
            entry.installedVersion = pImportedFile.version.ToString();
            entry.lastImportedFile = pImportedFile.fileName;
            entry.installedAtUtc = DateTime.UtcNow.ToString("O");

            this.Save();

            pPackage.hasInstalledVersion = true;
            pPackage.installedVersion = pImportedFile.version;
        }

        #endregion

        #region Private Methods

        private static RegistryData CreateEmptyRegistry()
        {
            return new RegistryData
            {
                schemaVersion = CURRENT_SCHEMA_VERSION,
                packages = new List<RegistryEntry>(),
            };
        }

        private static string GetRegistryPath()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

            return Path.Combine(
                projectRoot,
                "MrAmorphic",
                "SyntyPackageManager",
                "installed-packages.json");
        }

        private void Load()
        {
            if (!File.Exists(this.registryPath))
            {
                this.data = CreateEmptyRegistry();
                return;
            }

            try
            {
                var json = File.ReadAllText(this.registryPath);
                this.data = JsonUtility.FromJson<RegistryData>(json) ?? CreateEmptyRegistry();
                this.data.packages ??= new List<RegistryEntry>();
            }
            catch (Exception exception)
            {
                Debug.LogError($"Failed to load Synty package registry:\n" + $"{this.registryPath}\n\n" + exception);

                this.data = CreateEmptyRegistry();
            }
        }

        private void Save()
        {
            var directory = Path.GetDirectoryName(this.registryPath);

            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("Could not determine registry directory.");
            }

            Directory.CreateDirectory(directory);
            this.data.schemaVersion = CURRENT_SCHEMA_VERSION;
            this.data.packages = this.data.packages.OrderBy(pEntry => pEntry.id).ToList();
            var json = JsonUtility.ToJson(this.data, true);
            var temporaryPath = this.registryPath + ".tmp";
            var backupPath = this.registryPath + ".bak";

            File.WriteAllText(temporaryPath, json);

            if (File.Exists(this.registryPath))
            {
                File.Copy(this.registryPath, backupPath, true);
            }

            File.Copy(temporaryPath, this.registryPath, true);
            File.Delete(temporaryPath);
        }

        private bool TryGetInstalledVersion(string pPackageId, out SyntyVersion pVersion)
        {
            pVersion = default;

            var entry = this.data.packages.FirstOrDefault(pItem => string.Equals(pItem.id, pPackageId, StringComparison.Ordinal));

            if (entry == null)
            {
                return false;
            }

            return SyntyVersion.TryParse(entry.installedVersion, out pVersion);
        }

        #endregion

        #region Nested Types

        [Serializable]
        private sealed class RegistryData
        {
            #region Serialized Fields

            public int schemaVersion;
            public List<RegistryEntry> packages;

            #endregion
        }

        [Serializable]
        private sealed class RegistryEntry
        {
            #region Serialized Fields

            public string id;
            public string displayName;
            public string installedVersion;
            public string lastImportedFile;
            public string installedAtUtc;

            #endregion
        }

        #endregion

        internal string RegistryPath => this.registryPath;

        internal int Count => this.data.packages.Count;
    }
}