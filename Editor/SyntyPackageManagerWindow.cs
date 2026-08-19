// File Name:   SyntyPackageManagerWindow.cs
// Author:      Kristian Junttila
// Copyright:   (C) 2026 Kristian Junttila (Mr.Amorphic)

namespace MrAmorphic.SyntyPackageManager
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEngine;

    internal sealed class SyntyPackageManagerWindow : EditorWindow
    {
        #region Constants and Fields

        private readonly HashSet<string> expandedPackageIds = new ();
        private readonly Dictionary<string, Texture2D> previewCache = new ();
        private CategoryFilterMode categoryFilterMode = CategoryFilterMode.All;
        private string configuredDownloadPath;
        private string downloadDirectory;
        private SyntyDownloadPathMode downloadPathMode;
        private string errorMessage;
        private FilterMode filterMode = FilterMode.All;
        private List<SyntyPackage> packages = new ();
        private Vector2 scrollPosition;
        private SyntyPackageSettings settings;

        #endregion

        #region Enums

        private enum CategoryFilterMode
        {
            All,
            Animation,
            Interface,
            Polygon,
            Simple,
            Sidekick,
        }

        private enum FilterMode
        {
            All,
            Updates,
            Unknown,
            UpToDate,
        }

        #endregion

        #region Event Handlers

        private void OnImportStateChanged()
        {
            this.Refresh();
        }

        #endregion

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
                        previewPath = FindPreviewPath(latest.fullPath, pGroup.Key),
                    };

                    package.files.AddRange(files);

                    return package;
                })
                .OrderBy(pPackage => pPackage.displayName)
                .ToList();
        }

        private static void DrawDetailRow(string pLabel, string pValue)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(pLabel, EditorStyles.boldLabel, GUILayout.Width(140));
                EditorGUILayout.SelectableLabel(pValue ?? string.Empty, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            }
        }

        private static void DrawPathDetailRow(string pLabel, string pPath)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(pLabel, EditorStyles.boldLabel, GUILayout.Width(140));

                EditorGUILayout.SelectableLabel(pPath ?? string.Empty, GUILayout.Height(EditorGUIUtility.singleLineHeight));

                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(pPath) || !File.Exists(pPath)))
                {
                    if (GUILayout.Button("Show", GUILayout.Width(55)))
                    {
                        EditorUtility.RevealInFinder(pPath);
                    }
                }

                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(pPath)))
                {
                    if (GUILayout.Button("Copy", GUILayout.Width(55)))
                    {
                        EditorGUIUtility.systemCopyBuffer = pPath;
                    }
                }
            }
        }

        private static string FindPreviewPath(string pPackageFilePath, string pPackageId)
        {
            var directory = Path.GetDirectoryName(pPackageFilePath);

            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                return null;
            }

            var imageFiles = Directory.GetFiles(directory, "*.*", SearchOption.TopDirectoryOnly)
                .Where(pPath =>
                {
                    var extension = Path.GetExtension(pPath);
                    return extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
                           extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                           extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase);
                })
                .ToArray();

            var normalizedPackageId = NormalizePreviewName(pPackageId);

            foreach (var imagePath in imageFiles)
            {
                var imageName = Path.GetFileNameWithoutExtension(imagePath);

                while (imageName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                       imageName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                       imageName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                {
                    imageName = Path.GetFileNameWithoutExtension(imageName);
                }

                if (imageName.EndsWith("_ICON", StringComparison.OrdinalIgnoreCase))
                {
                    imageName = imageName.Substring(0, imageName.Length - "_ICON".Length);
                }

                var normalizedImageName = NormalizePreviewName(imageName);

                if (normalizedImageName == normalizedPackageId)
                {
                    return imagePath;
                }
            }

            return null;
        }

        private static string GetRelativePath(string pBaseDirectory, string pTargetDirectory)
        {
            var basePath = Path.GetFullPath(pBaseDirectory);

            var targetPath = Path.GetFullPath(pTargetDirectory);

            if (!basePath.EndsWith(Path.DirectorySeparatorChar.ToString()))
            {
                basePath += Path.DirectorySeparatorChar;
            }

            var baseUri = new Uri(basePath);
            var targetUri = new Uri(targetPath);
            var relativePath = Uri.UnescapeDataString(baseUri.MakeRelativeUri(targetUri).ToString());

            return relativePath.Replace('/', Path.DirectorySeparatorChar);
        }

        private static Color GetRowBackgroundColor(int pRowIndex)
        {
            if (EditorGUIUtility.isProSkin)
            {
                return pRowIndex % 2 == 0
                    ? new Color(1f, 1f, 1f, 0.018f)
                    : new Color(0f, 0f, 0f, 0.035f);
            }

            return pRowIndex % 2 == 0
                ? new Color(1f, 1f, 1f, 0.20f)
                : new Color(0f, 0f, 0f, 0.035f);
        }

        private static string GetStatusLabel(SyntyPackageStatus pStatus)
        {
            return pStatus switch
            {
                SyntyPackageStatus.UpToDate => "Up to date",
                SyntyPackageStatus.UpdateAvailable => "UPDATE AVAILABLE",
                SyntyPackageStatus.DownloadedOlder => "Downloaded older",
                _ => "Unknown",
            };
        }

        private static int GetStatusSortOrder(SyntyPackageStatus pStatus)
        {
            return pStatus switch
            {
                SyntyPackageStatus.UpdateAvailable => 0,
                SyntyPackageStatus.Unknown => 1,
                SyntyPackageStatus.DownloadedOlder => 2,
                SyntyPackageStatus.UpToDate => 3,
                _ => 4,
            };
        }

        private static GUIStyle GetStatusStyle(SyntyPackageStatus pStatus)
        {
            var baseStyle = pStatus switch
            {
                SyntyPackageStatus.UpdateAvailable => EditorStyles.boldLabel,
                SyntyPackageStatus.Unknown => EditorStyles.boldLabel,
                SyntyPackageStatus.DownloadedOlder => EditorStyles.boldLabel,
                _ => EditorStyles.label,
            };

            var style = new GUIStyle(baseStyle)
            {
                alignment = TextAnchor.MiddleLeft,
            };

            return style;
        }

        private static bool IsPackageCategory(SyntyPackage pPackage, string pPrefix)
        {
            if (pPackage == null || string.IsNullOrWhiteSpace(pPackage.id))
            {
                return false;
            }

            return pPackage.id.StartsWith(pPrefix, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizePreviewName(string pValue)
        {
            if (string.IsNullOrWhiteSpace(pValue))
            {
                return string.Empty;
            }

            var normalized = pValue
                .Replace("_", string.Empty)
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .ToLowerInvariant();

            return normalized switch
            {
                "polygonbowcrossbow" => "polygonbowandcrossbow",
                "simplecarsunityproject" => "simplecars",
                _ => normalized,
            };
        }

        [MenuItem("Tools/Mr.Amorphic/Synty Package Manager/Open Window")]
        private static void Open()
        {
            GetWindow<SyntyPackageManagerWindow>("Mr.Amorphic's Synty Package Manager");
        }

        private void BrowseForDownloadDirectory()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var startDirectory = Directory.Exists(this.downloadDirectory) ? this.downloadDirectory : projectRoot;
            var selectedDirectory = EditorUtility.OpenFolderPanel("Select Synty Download Directory", startDirectory, string.Empty);

            if (string.IsNullOrWhiteSpace(selectedDirectory))
            {
                return;
            }

            selectedDirectory = Path.GetFullPath(selectedDirectory);
            this.configuredDownloadPath = this.downloadPathMode == SyntyDownloadPathMode.Absolute ? selectedDirectory : GetRelativePath(projectRoot, selectedDirectory);
            this.SaveSettings();
        }

        private void ClearPreviewCache()
        {
            foreach (var texture in this.previewCache.Values)
            {
                if (texture != null)
                {
                    DestroyImmediate(texture);
                }
            }

            this.previewCache.Clear();
        }

        private void DrawPackageDetails(SyntyPackage pPackage)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(72);

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("Package details", EditorStyles.boldLabel);
                    EditorGUILayout.Space(2);

                    DrawDetailRow("Package ID", pPackage.id);
                    DrawDetailRow("Installed", pPackage.hasInstalledVersion ? pPackage.installedVersion.ToString() : "Unknown");
                    DrawDetailRow("Latest downloaded", pPackage.latestDownloaded != null ? pPackage.latestDownloaded.version.ToString() : "Unknown");
                    DrawDetailRow("Unity version", pPackage.latestDownloaded != null ? pPackage.latestDownloaded.unityVersion : "Unknown");
                    DrawDetailRow("Status", GetStatusLabel(pPackage.Status));
                    DrawDetailRow("Local versions", string.Join(", ", pPackage.files.OrderBy(pFile => pFile.version).Select(pFile => pFile.version.ToString())));

                    if (pPackage.latestDownloaded != null)
                    {
                        DrawDetailRow("Latest file", pPackage.latestDownloaded.fileName);
                        DrawPathDetailRow("File path", pPackage.latestDownloaded.fullPath);
                    }

                    if (!string.IsNullOrWhiteSpace(pPackage.previewPath))
                    {
                        DrawPathDetailRow("Preview", pPackage.previewPath);
                    }
                    else
                    {
                        DrawDetailRow("Preview", "None");
                    }
                }
            }

            EditorGUILayout.Space(2);
        }

        private void DrawPackageList()
        {
            IEnumerable<SyntyPackage> visiblePackages = this.packages;

            visiblePackages = this.filterMode switch
            {
                FilterMode.Updates => visiblePackages.Where(pPackage => pPackage.Status == SyntyPackageStatus.UpdateAvailable),
                FilterMode.Unknown => visiblePackages.Where(pPackage => pPackage.Status == SyntyPackageStatus.Unknown),
                FilterMode.UpToDate => visiblePackages.Where(pPackage => pPackage.Status == SyntyPackageStatus.UpToDate),
                _ => visiblePackages,
            };

            visiblePackages = this.categoryFilterMode switch
            {
                CategoryFilterMode.Animation => visiblePackages.Where(pPackage => IsPackageCategory(pPackage, "ANIMATION_")),
                CategoryFilterMode.Interface => visiblePackages.Where(pPackage => IsPackageCategory(pPackage, "INTERFACE_")),
                CategoryFilterMode.Polygon => visiblePackages.Where(pPackage => IsPackageCategory(pPackage, "POLYGON_")),
                CategoryFilterMode.Simple => visiblePackages.Where(pPackage => IsPackageCategory(pPackage, "SIMPLE_")),
                CategoryFilterMode.Sidekick => visiblePackages.Where(pPackage => IsPackageCategory(pPackage, "SIDEKICK_")),
                _ => visiblePackages,
            };

            var visiblePackageList = visiblePackages.OrderBy(pPackage => GetStatusSortOrder(pPackage.Status)).ThenBy(pPackage => pPackage.displayName).ToList();

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Space(72);
                GUILayout.Label("Package", GUILayout.MinWidth(260));
                GUILayout.Label("Installed", GUILayout.Width(100));
                GUILayout.Label("Downloaded", GUILayout.Width(100));
                GUILayout.Label("Status", GUILayout.Width(140));
                GUILayout.Label("Action", GUILayout.Width(100));
            }

            this.scrollPosition = EditorGUILayout.BeginScrollView(this.scrollPosition);

            for (var i = 0; i < visiblePackageList.Count; i++)
            {
                var package = visiblePackageList[i];

                this.DrawPackageRow(package, i);

                if (this.expandedPackageIds.Contains(package.id))
                {
                    this.DrawPackageDetails(package);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawPackageRow(SyntyPackage pPackage, int pRowIndex)
        {
            var rowRect = EditorGUILayout.BeginHorizontal(GUILayout.Height(52));

            if (Event.current.type == EventType.Repaint)
            {
                var rowColor = GetRowBackgroundColor(pRowIndex);
                EditorGUI.DrawRect(rowRect, rowColor);
            }

            var isExpanded = this.expandedPackageIds.Contains(pPackage.id);
            var foldoutStyle = new GUIStyle(EditorStyles.foldout)
            {
                fixedWidth = 16,
            };

            var newExpanded = EditorGUILayout.Foldout(isExpanded, GUIContent.none, true, foldoutStyle);

            if (newExpanded != isExpanded)
            {
                this.SetPackageExpanded(pPackage.id, newExpanded);
            }

            var preview = this.GetPreviewTexture(pPackage.previewPath);

            if (preview != null)
            {
                GUILayout.Label(preview, GUILayout.Width(48), GUILayout.Height(48));
            }
            else
            {
                GUILayout.Space(52);
            }

            var packageNameStyle = pPackage.Status == SyntyPackageStatus.UpdateAvailable ? EditorStyles.boldLabel : EditorStyles.label;

            GUILayout.Label(pPackage.displayName, packageNameStyle, GUILayout.MinWidth(260), GUILayout.Height(48));
            GUILayout.Label(pPackage.hasInstalledVersion ? pPackage.installedVersion.ToString() : "Unknown", GUILayout.Width(100), GUILayout.Height(48));
            GUILayout.Label(pPackage.latestDownloaded.version.ToString(), GUILayout.Width(100), GUILayout.Height(48));
            GUILayout.Label(GetStatusLabel(pPackage.Status), GetStatusStyle(pPackage.Status), GUILayout.Width(140), GUILayout.Height(48));

            var canInstall = !SyntyPackageImportService.IsImporting && pPackage.latestDownloaded != null;

            var actionLabel = pPackage.Status switch
            {
                SyntyPackageStatus.UpdateAvailable => "Install Update",
                SyntyPackageStatus.UpToDate => "Reinstall",
                _ => "Install",
            };

            var actionRect = GUILayoutUtility.GetRect(100, 28, GUILayout.Width(100), GUILayout.Height(28));

            using (new EditorGUI.DisabledScope(!canInstall))
            {
                if (GUI.Button(actionRect, actionLabel))
                {
                    SyntyPackageImportService.TryInstall(pPackage);
                }
            }

            EditorGUILayout.EndHorizontal();

            if (Event.current.type == EventType.MouseDown &&
                Event.current.button == 0 &&
                rowRect.Contains(Event.current.mousePosition) &&
                !actionRect.Contains(Event.current.mousePosition))
            {
                this.SetPackageExpanded(pPackage.id, !isExpanded);
                Event.current.Use();
                this.Repaint();
            }
        }

        private void DrawSummary()
        {
            var total = this.packages.Count;
            var upToDate = this.packages.Count(pPackage => pPackage.Status == SyntyPackageStatus.UpToDate);
            var updates = this.packages.Count(pPackage => pPackage.Status == SyntyPackageStatus.UpdateAvailable);
            var unknown = this.packages.Count(pPackage => pPackage.Status == SyntyPackageStatus.Unknown);
            var downloadedOlder = this.packages.Count(pPackage => pPackage.Status == SyntyPackageStatus.DownloadedOlder);

            EditorGUILayout.LabelField(
                $"Packages: {total}    " +
                $"Up to date: {upToDate}    " +
                $"Updates: {updates}    " +
                $"Unknown: {unknown}    " +
                $"Older downloads: {downloadedOlder}",
                EditorStyles.boldLabel);

            EditorGUILayout.Space(4);

            using (new EditorGUI.DisabledScope(updates == 0 || SyntyPackageImportService.IsImporting))
            {
                if (GUILayout.Button($"Install All Updates ({updates})", GUILayout.Height(28)))
                {
                    SyntyPackageImportService.TryInstallAll(this.packages);
                }
            }

            if (SyntyPackageImportService.IsImporting)
            {
                var activeName = SyntyPackageImportService.ActivePackageName;
                var progressText = string.IsNullOrEmpty(activeName) ? "Waiting for Unity..." : $"Importing: {activeName}";

                EditorGUILayout.HelpBox(
                    $"{progressText}\n" +
                    $"Processed: " +
                    $"{SyntyPackageImportService.CompletedJobCount} / " +
                    $"{SyntyPackageImportService.TotalJobCount}",
                    MessageType.Info);
            }
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Synty Package Manager", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Rescan", GUILayout.Width(80)))
                {
                    this.Refresh();
                }
            }

            EditorGUILayout.Space(4);
            EditorGUI.BeginChangeCheck();

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Download Path", GUILayout.Width(100));
                this.downloadPathMode = (SyntyDownloadPathMode)EditorGUILayout.EnumPopup(this.downloadPathMode, GUILayout.Width(90));
                this.configuredDownloadPath = EditorGUILayout.TextField(this.configuredDownloadPath);

                if (GUILayout.Button("Browse", GUILayout.Width(70)))
                {
                    this.BrowseForDownloadDirectory();
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                this.SaveSettings();
            }

            EditorGUILayout.LabelField("Resolved Path", this.downloadDirectory ?? "Unknown");
            EditorGUILayout.Space(4);

            this.filterMode = (FilterMode)GUILayout.Toolbar((int)this.filterMode,
                new[]
                {
                    "All",
                    "Updates",
                    "Unknown",
                    "Up to date",
                });

            this.categoryFilterMode = (CategoryFilterMode)GUILayout.Toolbar((int)this.categoryFilterMode,
                new[]
                {
                    "All",
                    "Animation",
                    "Interface",
                    "Polygon",
                    "Simple",
                    "Sidekick",
                });
        }

        private string GetDownloadDirectory()
        {
            this.settings ??= new SyntyPackageSettings();

            return this.settings.GetDownloadDirectory();
        }

        private Texture2D GetPreviewTexture(string pPreviewPath)
        {
            if (string.IsNullOrWhiteSpace(pPreviewPath) || !File.Exists(pPreviewPath))
            {
                return null;
            }

            if (this.previewCache.TryGetValue(pPreviewPath, out var cachedTexture))
            {
                return cachedTexture;
            }

            try
            {
                var data = File.ReadAllBytes(pPreviewPath);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);

                if (!texture.LoadImage(data))
                {
                    DestroyImmediate(texture);
                    this.previewCache[pPreviewPath] = null;

                    return null;
                }

                texture.hideFlags = HideFlags.HideAndDontSave;
                this.previewCache[pPreviewPath] = texture;

                return texture;
            }
            catch
            {
                this.previewCache[pPreviewPath] = null;

                return null;
            }
        }

        private void Refresh()
        {
            this.errorMessage = null;
            this.ClearPreviewCache();
            this.packages.Clear();
            this.downloadDirectory = this.GetDownloadDirectory();

            if (!Directory.Exists(this.downloadDirectory))
            {
                this.errorMessage = $"Synty download directory was not found:\n" + this.downloadDirectory;
                this.Repaint();

                return;
            }

            var packageFiles = Directory.GetFiles(this.downloadDirectory, "*.unitypackage", SearchOption.TopDirectoryOnly);
            var parsedFiles = new List<SyntyPackageFile>();

            foreach (var fullPath in packageFiles)
            {
                if (SyntyPackageFilenameParser.TryParse(fullPath, out var packageFile, out _))
                {
                    parsedFiles.Add(packageFile);
                }
            }

            this.packages = BuildPackages(parsedFiles);
            var registry = new SyntyPackageRegistry();
            registry.ApplyTo(this.packages);

            this.Repaint();
        }

        private void SaveSettings()
        {
            this.settings ??= new SyntyPackageSettings();
            this.settings.downloadPathMode = this.downloadPathMode;
            this.settings.downloadPath = this.configuredDownloadPath;
            this.settings.Save();
            this.Refresh();
        }

        private void SetPackageExpanded(string pPackageId, bool pExpanded)
        {
            if (pExpanded)
            {
                this.expandedPackageIds.Add(pPackageId);
            }
            else
            {
                this.expandedPackageIds.Remove(pPackageId);
            }
        }

        #endregion

        #region Unity Methods

        private void OnEnable()
        {
            SyntyPackageImportService.ImportStateChanged += this.OnImportStateChanged;
            this.settings = new SyntyPackageSettings();
            this.downloadPathMode = this.settings.downloadPathMode;
            this.configuredDownloadPath = this.settings.downloadPath;
            this.Refresh();
        }

        private void OnDisable()
        {
            SyntyPackageImportService.ImportStateChanged -= this.OnImportStateChanged;
            this.ClearPreviewCache();
        }

        private void OnGUI()
        {
            this.DrawToolbar();
            EditorGUILayout.Space(8);

            if (!string.IsNullOrEmpty(this.errorMessage))
            {
                EditorGUILayout.HelpBox(this.errorMessage, MessageType.Error);

                return;
            }

            this.DrawSummary();

            EditorGUILayout.Space(8);

            this.DrawPackageList();
        }

        #endregion
    }
}