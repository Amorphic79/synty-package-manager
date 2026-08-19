// File Name:   SyntyPackage.cs
// Author:      Kristian Junttila
// Copyright:   (C) 2026 Kristian Junttila (Mr.Amorphic)

namespace MrAmorphic.SyntyPackageManager
{
    using System;
    using System.Collections.Generic;

    internal enum SyntyPackageStatus
    {
        Unknown,
        UpToDate,
        UpdateAvailable,
        DownloadedOlder,
    }

    [Serializable]
    internal sealed class SyntyPackage
    {
        #region Constants and Fields

        public readonly List<SyntyPackageFile> files = new ();

        #endregion

        #region Serialized Fields

        public string id;
        public string displayName;
        public string previewPath;
        public SyntyPackageFile latestDownloaded;
        public bool hasInstalledVersion;
        public SyntyVersion installedVersion;

        #endregion

        #region Public Properties

        public SyntyPackageStatus Status
        {
            get
            {
                if (!this.hasInstalledVersion)
                {
                    return SyntyPackageStatus.Unknown;
                }

                var comparison = this.latestDownloaded.version.CompareTo(this.installedVersion);

                if (comparison > 0)
                {
                    return SyntyPackageStatus.UpdateAvailable;
                }

                if (comparison < 0)
                {
                    return SyntyPackageStatus.DownloadedOlder;
                }

                return SyntyPackageStatus.UpToDate;
            }
        }

        #endregion
    }

    [Serializable]
    internal sealed class SyntyPackageFile
    {
        #region Serialized Fields

        public string fileName;
        public string fullPath;
        public string packageId;
        public string displayName;
        public string unityVersion;
        public SyntyVersion version;

        #endregion
    }

    [Serializable]
    internal readonly struct SyntyVersion :
        IComparable<SyntyVersion>,
        IEquatable<SyntyVersion>
    {
        #region Constants and Fields

        public readonly int major;
        public readonly int minor;
        public readonly int patch;

        #endregion

        #region Constructors and Destructors

        public SyntyVersion(int pMajor, int pMinor = 0, int pPatch = 0)
        {
            this.major = pMajor;
            this.minor = pMinor;
            this.patch = pPatch;
        }

        #endregion

        #region Public Methods

        public static bool operator >(SyntyVersion pLeft, SyntyVersion pRight)
        {
            return pLeft.CompareTo(pRight) > 0;
        }

        public static bool operator >=(SyntyVersion pLeft, SyntyVersion pRight)
        {
            return pLeft.CompareTo(pRight) >= 0;
        }

        public static bool operator <(SyntyVersion pLeft, SyntyVersion pRight)
        {
            return pLeft.CompareTo(pRight) < 0;
        }

        public static bool operator <=(SyntyVersion pLeft, SyntyVersion pRight)
        {
            return pLeft.CompareTo(pRight) <= 0;
        }

        public static bool TryParse(string pValue, out SyntyVersion pVersion)
        {
            pVersion = default;

            if (string.IsNullOrWhiteSpace(pValue))
            {
                return false;
            }

            var normalized = pValue
                .Trim()
                .TrimStart('v', 'V')
                .Replace('_', '.');

            var parts = normalized.Split('.', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 1 || parts.Length > 3)
            {
                return false;
            }

            if (!int.TryParse(parts[0], out var major))
            {
                return false;
            }

            var minor = 0;
            var patch = 0;

            if (parts.Length >= 2 && !int.TryParse(parts[1], out minor))
            {
                return false;
            }

            if (parts.Length >= 3 && !int.TryParse(parts[2], out patch))
            {
                return false;
            }

            pVersion = new SyntyVersion(major, minor, patch);

            return true;
        }

        public override bool Equals(object pObj)
        {
            return pObj is SyntyVersion other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(this.major, this.minor, this.patch);
        }

        public override string ToString()
        {
            return $"{this.major}.{this.minor}.{this.patch}";
        }

        public int CompareTo(SyntyVersion pOther)
        {
            var result = this.major.CompareTo(pOther.major);

            if (result != 0)
            {
                return result;
            }

            result = this.minor.CompareTo(pOther.minor);

            if (result != 0)
            {
                return result;
            }

            return this.patch.CompareTo(pOther.patch);
        }

        public bool Equals(SyntyVersion pOther)
        {
            return this.major == pOther.major && this.minor == pOther.minor && this.patch == pOther.patch;
        }

        #endregion
    }
}