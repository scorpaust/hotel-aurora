#nullable enable

using System.Linq;
using Aurora.Persistence;
using Aurora.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F2-04 Localization": the English locale, the tables from Localization/*.csv,
    /// and LocalizationBootstrap on the Boot scene. Removes the single "Gameplay" table they
    /// replace. Idempotent.
    /// </summary>
    public static class LocalizationSetup
    {
        private const string LocalizationFolder = "Assets/_Project/Localization";
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string OldTable = "Gameplay";

        [MenuItem("Aurora/Setup/F2-04 Localization")]
        public static void Run()
        {
            if (LocalizationEditorSettings.GetLocale("en") == null)
            {
                var english = Locale.CreateLocale("en");
                AssetDatabase.CreateAsset(english, $"{LocalizationFolder}/English (en).asset");
                LocalizationEditorSettings.AddLocale(english);
            }

            var source = LocalizationEditorSettings.GetLocale(LocalizationService.SourceLocale);
            LocalizationSettings.ProjectLocale = source;
            EditorUtility.SetDirty(LocalizationEditorSettings.ActiveLocalizationSettings);

            LocalizationCsv.ImportAll();
            RemoveOldTable();
            SetUpBootScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[LocalizationSetup] F2-04 localization set up.");
        }

        private static void RemoveOldTable()
        {
            var old = LocalizationEditorSettings.GetStringTableCollection(OldTable);
            if (old == null)
                return;

            var paths = old.StringTables.Select(AssetDatabase.GetAssetPath)
                .Append(AssetDatabase.GetAssetPath(old.SharedData))
                .Append(AssetDatabase.GetAssetPath(old)).ToList();
            foreach (var path in paths)
                AssetDatabase.DeleteAsset(path);
        }

        private static void SetUpBootScene()
        {
            var open = EditorSceneManager.GetSceneByPath(BootScenePath);
            var wasOpen = open.isLoaded;
            var boot = wasOpen ? open : EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);

            var bootstrap = boot.GetRootGameObjects().FirstOrDefault(r => r.GetComponent<PersistenceBootstrap>() != null);
            if (bootstrap == null)
                Debug.LogError("[LocalizationSetup] No PersistenceBootstrap in Boot.unity: run the F1-06 setup first.");
            else if (bootstrap.GetComponent<LocalizationBootstrap>() == null)
                bootstrap.AddComponent<LocalizationBootstrap>();

            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);
            if (!wasOpen)
                EditorSceneManager.CloseScene(boot, removeScene: true);
        }
    }
}
