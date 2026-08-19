// File Name:   SyntyPackageImportService.cs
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

    [InitializeOnLoad]
    internal static class SyntyPackageImportService
    {
        #region Constants and Fields

        private const string QUEUE_STATE_KEY = "SyntyPackageManager.ImportQueueState";
        private static readonly Queue<ImportJob> QUEUE = new ();
        private static ImportJob activeJob;
        private static int completedJobCount;
        private static int failedJobCount;
        private static int succeededJobCount;
        private static int totalJobCount;
        private static bool waitingForEditor;

        #endregion

        #region Constructors and Destructors

        static SyntyPackageImportService()
        {
            AssetDatabase.importPackageCompleted += OnImportPackageCompleted;
            AssetDatabase.importPackageFailed += OnImportPackageFailed;
            AssetDatabase.importPackageCancelled += OnImportPackageCancelled;

            RestoreQueueState();

            if (QUEUE.Count > 0)
            {
                ScheduleNextImport();
            }
        }

        #endregion

        #region Public Methods

        internal static bool TryInstall(SyntyPackage pPackage)
        {
            if (pPackage == null)
            {
                throw new ArgumentNullException(nameof(pPackage));
            }

            if (IsImporting)
            {
                Debug.LogWarning("A Synty package import is already in progress.");
                return false;
            }

            if (pPackage.latestDownloaded == null)
            {
                Debug.LogError($"Package '{pPackage.displayName}' has no downloaded package file.");
                return false;
            }

            ResetQueue();
            QUEUE.Enqueue(CreateJob(pPackage, pPackage.latestDownloaded));
            totalJobCount = 1;
            completedJobCount = 0;

            SaveQueueState();
            ScheduleNextImport();

            return true;
        }

        internal static bool TryInstallAll(IEnumerable<SyntyPackage> pPackages)
        {
            if (pPackages == null)
            {
                throw new ArgumentNullException(nameof(pPackages));
            }

            if (IsImporting)
            {
                Debug.LogWarning("A Synty package import is already in progress.");
                return false;
            }

            var updates = pPackages
                .Where(pPackage => pPackage.Status == SyntyPackageStatus.UpdateAvailable)
                .OrderBy(pPackage => pPackage.displayName)
                .ToList();

            if (updates.Count == 0)
            {
                Debug.Log("No Synty package updates are available.");
                return false;
            }

            ResetQueue();

            foreach (var package in updates)
            {
                QUEUE.Enqueue(CreateJob(package, package.latestDownloaded));
            }

            totalJobCount = QUEUE.Count;
            completedJobCount = 0;

            Debug.Log($"Queued {totalJobCount} Synty package update(s) for import.");

            SaveQueueState();
            ScheduleNextImport();

            return true;
        }

        #endregion

        #region Event Handlers

        private static void OnImportPackageCancelled(string pPackageName)
        {
            if (activeJob == null)
            {
                return;
            }

            Debug.LogWarning(
                $"Synty package import was cancelled.\n\n" +
                $"{activeJob.displayName}\n" +
                $"Version: {activeJob.version}\n" +
                $"Unity package callback: {pPackageName}");

            FinishCurrentJob(false);
        }

        private static void OnImportPackageCompleted(string pPackageName)
        {
            if (activeJob == null)
            {
                return;
            }

            try
            {
                if (!SyntyVersion.TryParse(activeJob.version, out var version))
                {
                    throw new InvalidOperationException($"Could not parse queued version '{activeJob.version}'.");
                }

                var package = new SyntyPackage
                {
                    id = activeJob.packageId,
                    displayName = activeJob.displayName,
                };

                var file = new SyntyPackageFile
                {
                    fileName = activeJob.fileName,
                    fullPath = activeJob.fullPath,
                    packageId = activeJob.packageId,
                    displayName = activeJob.displayName,
                    version = version,
                };

                var registry = new SyntyPackageRegistry();

                registry.SetInstalledVersion(package, file);

                Debug.Log(
                    $"Synty package import completed.\n\n" +
                    $"{activeJob.displayName}\n" +
                    $"Installed version: {activeJob.version}\n" +
                    $"Unity package callback: {pPackageName}");
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"The package imported, but its installed-version registry could not be updated.\n\n" +
                    $"{activeJob.displayName} {activeJob.version}\n\n" +
                    exception);

                FinishCurrentJob(false);

                return;
            }

            FinishCurrentJob(true);
        }

        private static void OnImportPackageFailed(string pPackageName, string pErrorMessage)
        {
            if (activeJob == null)
            {
                return;
            }

            Debug.LogError(
                $"Synty package import failed.\n\n" +
                $"{activeJob.displayName}\n" +
                $"Version: {activeJob.version}\n" +
                $"Unity package callback: {pPackageName}\n" +
                $"Error: {pErrorMessage}");

            FinishCurrentJob(false);
        }

        #endregion

        #region Private Methods

        private static void ClearPersistedQueueState()
        {
            SessionState.EraseString(QUEUE_STATE_KEY);
        }

        private static ImportJob CreateJob(SyntyPackage pPackage, SyntyPackageFile pFile)
        {
            return new ImportJob
            {
                packageId = pPackage.id,
                displayName = pPackage.displayName,
                fileName = pFile.fileName,
                fullPath = pFile.fullPath,
                version = pFile.version.ToString(),
            };
        }

        private static void FinishCurrentJob(bool pSucceeded)
        {
            completedJobCount++;

            if (pSucceeded)
            {
                succeededJobCount++;
            }
            else
            {
                failedJobCount++;
            }

            activeJob = null;

            SaveQueueState();
            ImportStateChanged?.Invoke();

            if (QUEUE.Count > 0)
            {
                ScheduleNextImport();
                return;
            }

            var total = totalJobCount;
            var completed = completedJobCount;
            var succeededCount = succeededJobCount;
            var failedCount = failedJobCount;

            ClearPersistedQueueState();

            totalJobCount = 0;
            completedJobCount = 0;
            succeededJobCount = 0;
            failedJobCount = 0;
            waitingForEditor = false;

            Debug.Log(
                $"Synty package import queue finished.\n\n" +
                $"Processed: {completed}/{total}\n" +
                $"Succeeded: {succeededCount}\n" +
                $"Failed/Cancelled: {failedCount}");

            ImportStateChanged?.Invoke();
        }

        private static void ResetQueue()
        {
            succeededJobCount = 0;
            failedJobCount = 0;
            QUEUE.Clear();
            activeJob = null;
            totalJobCount = 0;
            completedJobCount = 0;
            waitingForEditor = false;

            EditorApplication.update -= WaitForEditorAndStartNext;

            ClearPersistedQueueState();
        }

        private static void RestoreQueueState()
        {
            var json = SessionState.GetString(QUEUE_STATE_KEY, string.Empty);

            if (string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            try
            {
                var state = JsonUtility.FromJson<ImportQueueState>(json);

                if (state == null)
                {
                    return;
                }

                succeededJobCount = state.savedSucceededJobCount;
                failedJobCount = state.savedFailedJobCount;
                activeJob = state.savedActiveJob;
                totalJobCount = state.savedTotalJobCount;
                completedJobCount = state.savedCompletedJobCount;
                waitingForEditor = state.savedWaitingForEditor;

                QUEUE.Clear();

                if (state.queuedJobs != null)
                {
                    foreach (var job in state.queuedJobs)
                    {
                        QUEUE.Enqueue(job);
                    }
                }

                if (waitingForEditor)
                {
                    waitingForEditor = false;
                    ScheduleNextImport();
                }

                ImportStateChanged?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogError($"Failed to restore Synty import queue state.\n\n" + exception);
                ResetQueue();
            }
        }

        private static void SaveQueueState()
        {
            var state = new ImportQueueState
            {
                savedActiveJob = activeJob,
                queuedJobs = QUEUE.ToList(),
                savedWaitingForEditor = waitingForEditor,
                savedTotalJobCount = totalJobCount,
                savedCompletedJobCount = completedJobCount,
                savedSucceededJobCount = succeededJobCount,
                savedFailedJobCount = failedJobCount,
            };

            var json = JsonUtility.ToJson(state);

            SessionState.SetString(QUEUE_STATE_KEY, json);
        }

        private static void ScheduleNextImport()
        {
            if (activeJob != null || QUEUE.Count == 0)
            {
                return;
            }

            waitingForEditor = true;
            SaveQueueState();
            ImportStateChanged?.Invoke();

            EditorApplication.update -= WaitForEditorAndStartNext;
            EditorApplication.update += WaitForEditorAndStartNext;
        }

        private static void StartNextImport()
        {
            if (activeJob != null || QUEUE.Count == 0)
            {
                return;
            }

            activeJob = QUEUE.Dequeue();

            SaveQueueState();
            ImportStateChanged?.Invoke();

            if (!File.Exists(activeJob.fullPath))
            {
                Debug.LogError($"Synty package file no longer exists:\n" + activeJob.fullPath);
                FinishCurrentJob(false);

                return;
            }

            Debug.Log(
                $"Importing Synty package " +
                $"{completedJobCount + 1}/{totalJobCount}:\n" +
                $"{activeJob.displayName}\n" +
                $"Version: {activeJob.version}\n" +
                $"File: {activeJob.fullPath}");

            try
            {
                AssetDatabase.ImportPackage(activeJob.fullPath, false);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Failed to start Synty package import:\n" + $"{activeJob.fullPath}\n\n" + exception);
                FinishCurrentJob(false);
            }
        }

        private static void WaitForEditorAndStartNext()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            EditorApplication.update -= WaitForEditorAndStartNext;
            waitingForEditor = false;
            StartNextImport();
        }

        #endregion

        #region Nested Types

        [Serializable]
        private sealed class ImportJob
        {
            #region Serialized Fields

            public string packageId;
            public string displayName;
            public string fileName;
            public string fullPath;
            public string version;

            #endregion
        }

        [Serializable]
        private sealed class ImportQueueState
        {
            #region Serialized Fields

            public ImportJob savedActiveJob;
            public List<ImportJob> queuedJobs;
            public bool savedWaitingForEditor;
            public int savedSucceededJobCount;
            public int savedFailedJobCount;
            public int savedTotalJobCount;
            public int savedCompletedJobCount;

            #endregion
        }

        #endregion

        internal static event Action ImportStateChanged;

        internal static bool IsImporting => activeJob != null || QUEUE.Count > 0 || waitingForEditor;

        internal static int TotalJobCount => totalJobCount;

        internal static int CompletedJobCount => completedJobCount;

        internal static string ActivePackageName => activeJob?.displayName;
    }
}