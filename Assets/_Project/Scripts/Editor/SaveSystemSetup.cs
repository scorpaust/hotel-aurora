#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using Aurora.Persistence;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F1-06 Save System": creates the save system's data (item catalog, flag
    /// registry, checkpoint event, debug panel settings), puts PersistenceBootstrap and the
    /// dev-only DebugSavePanel on the Boot scene's bootstrap object, and makes the sandbox an
    /// Addressable scene in a "Dev" group so the debug menu can open it from a build. Idempotent:
    /// re-running only fills in what is missing. Opens Boot additively and saves only Boot.
    /// </summary>
    public static class SaveSystemSetup
    {
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string SandboxScenePath = "Assets/Tests/Scenes/SCN_PrototypeSandbox.unity";
        private const string ItemCatalogPath = "Assets/_Project/Data/SO_ItemCatalog.asset";
        private const string ItemsFolder = "Assets/_Project/Data/Items";
        public const string CheckpointEventPath = "Assets/_Project/Data/Events/SO_CheckpointSaved.asset";
        private const string DebugPanelSettingsPath = "Assets/_Project/UI/SO_DebugPanelSettings.asset";
        private const string ThemePath = "Assets/_Project/UI/Themes/Aurora.tss";
        private const string DebugUssPath = "Assets/_Project/UI/Debug/USS_DebugSavePanel.uss";
        private const string DebugPanelObjectName = "DEV_DebugSavePanel";

        private static readonly string[] KnownFlags =
        {
            "f1_02.test.gate",
            "sandbox.f1_05.panel.open",
            "sandbox.f1_05.wire.cut",
            "sandbox.f1_05.pickup.screwdriver",
            "sandbox.f1_05.pickup.pliers",
            "sandbox.f1_05.pickup.electrical_tape",
            "sandbox.f1_05.pickup.brass_key"
        };

        [MenuItem("Aurora/Setup/F1-06 Save System")]
        public static void Run()
        {
            var catalog = GetOrCreateItemCatalog();
            GetOrCreateFlagRegistry();
            GetOrCreate<GameEvent>(CheckpointEventPath);
            var debugSettings = GetOrCreateDebugPanelSettings();
            AssetDatabase.SaveAssets();

            SetUpBootScene(catalog, debugSettings);
            MakeSandboxAddressable();
            FlagKeysGenerator.Generate();

            Debug.Log("[SaveSystemSetup] F1-06 save system set up.");
        }

        private static ItemCatalog GetOrCreateItemCatalog()
        {
            var catalog = GetOrCreate<ItemCatalog>(ItemCatalogPath);
            var items = new List<ItemDefinition>();
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemsFolder }))
                items.Add(AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)));

            catalog.SetItems(items);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void GetOrCreateFlagRegistry()
        {
            var registry = GetOrCreate<FlagRegistry>(FlagKeysGenerator.RegistryPath);
            var entries = new List<FlagRegistry.Entry>(registry.Entries);
            foreach (var key in KnownFlags)
            {
                if (!entries.Exists(e => e.Key == key))
                    entries.Add(new FlagRegistry.Entry { Key = key, Description = "Sandbox / test flag." });
            }

            registry.SetEntries(entries);
            EditorUtility.SetDirty(registry);
        }

        /// <summary>uispec.md §4: its own panel above HUD and Overlay.</summary>
        private static PanelSettings GetOrCreateDebugPanelSettings()
        {
            var settings = GetOrCreate<PanelSettings>(DebugPanelSettingsPath);
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 0.5f;
            settings.sortingOrder = 20;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static void SetUpBootScene(ItemCatalog catalog, PanelSettings debugSettings)
        {
            var alreadyOpen = EditorSceneManager.GetSceneByPath(BootScenePath);
            var boot = alreadyOpen.isLoaded ? alreadyOpen : EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);

            GameObject? bootstrap = null;
            foreach (var root in boot.GetRootGameObjects())
            {
                // By component type name: Aurora.Editor does not reference Aurora.Input/Platform.
                foreach (var component in root.GetComponents<Component>())
                {
                    if (component != null && component.GetType().Name == "GameBootstrap")
                        bootstrap = root;
                }
            }

            if (bootstrap == null)
            {
                Debug.LogError("[SaveSystemSetup] No bootstrap GameObject found in Boot.unity.");
                return;
            }

            var persistence = bootstrap.GetComponent<PersistenceBootstrap>() ?? bootstrap.AddComponent<PersistenceBootstrap>();
            var so = new SerializedObject(persistence);
            so.FindProperty("_itemCatalog").objectReferenceValue = catalog;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject? debugPanel = null;
            foreach (var root in boot.GetRootGameObjects())
            {
                if (root.name == DebugPanelObjectName)
                    debugPanel = root;
            }

            if (debugPanel == null)
            {
                debugPanel = new GameObject(DebugPanelObjectName);
                EditorSceneManager.MoveGameObjectToScene(debugPanel, boot);
            }

            var document = debugPanel.GetComponent<UIDocument>() ?? debugPanel.AddComponent<UIDocument>();
            document.panelSettings = debugSettings;
            var panel = debugPanel.GetComponent<DebugSavePanel>() ?? debugPanel.AddComponent<DebugSavePanel>();
            var panelSo = new SerializedObject(panel);
            panelSo.FindProperty("_styleSheet").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>(DebugUssPath);
            panelSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);
            if (!alreadyOpen.isLoaded)
                EditorSceneManager.CloseScene(boot, removeScene: true);
        }

        private static void MakeSandboxAddressable()
        {
            AddressablesSetup.Initialize();
            var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.GetSettings(true);
            var group = AddressablesSetup.GetOrCreateGroup(settings, "Dev");
            AddressablesSetup.AddSceneAsAddressable(settings, SandboxScenePath, group);
            AssetDatabase.SaveAssets();
        }

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
