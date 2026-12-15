#nullable enable

using Aurora.Core;
using Aurora.Gameplay;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F1-11 HUD": creates the HUD's events, sets import settings for the Unity AI
    /// HUD art and gives the items their icons, puts the HUD
    /// (UIDocument + HudPanel) on the Boot scene so it exists in every scene, and wires the
    /// lantern's overheat events on the Tomás prefab and the dev menu's test memory event.
    /// Idempotent. Opens Boot additively and saves only Boot.
    /// </summary>
    public static class HudSetup
    {
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string HudObjectName = "HUD";
        private const string EventsFolder = "Assets/_Project/Data/Events";
        private const string MemoryEventPath = EventsFolder + "/SO_MemoryRecovered.asset";
        private const string OverheatStartedPath = EventsFolder + "/SO_LanternOverheatStarted.asset";
        private const string OverheatEndedPath = EventsFolder + "/SO_LanternOverheatEnded.asset";
        private const string ThoughtEventPath = EventsFolder + "/SO_TomasThought.asset";
        private const string HudPanelSettingsPath = "Assets/_Project/UI/SO_HUDPanelSettings.asset";
        private const string HudUxmlPath = "Assets/_Project/UI/HUD/UXML_Hud.uxml";
        private const string OldVignettePath = "Assets/_Project/UI/HUD/TEX_Vignette.png";
        private const string ArtFolder = "Assets/_Project/UI/HUD/Art";
        private const string ItemsFolder = "Assets/_Project/Data/Items";

        private static readonly (string itemPath, string iconName)[] ItemIcons =
        {
            (ItemsFolder + "/SO_Item_Screwdriver.asset", "SPR_ItemScrewdriver"),
            (ItemsFolder + "/SO_Item_Pliers.asset", "SPR_ItemPliers"),
            (ItemsFolder + "/SO_Item_ElectricalTape.asset", "SPR_ItemElectricalTape"),
            (ItemsFolder + "/SO_Item_BrassKey.asset", "SPR_ItemBrassKey"),
        };
        private const string TomasPrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";

        [MenuItem("Aurora/Setup/F1-11 HUD")]
        public static void Run()
        {
            var memory = GetOrCreate<GameEventString>(MemoryEventPath);
            var overheatStarted = GetOrCreate<GameEvent>(OverheatStartedPath);
            var overheatEnded = GetOrCreate<GameEvent>(OverheatEndedPath);
            ConfigureArt();
            AssignItemIcons();
            // The procedural radial vignette was replaced by the Unity AI mould vignette.
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(OldVignettePath) != null)
                AssetDatabase.DeleteAsset(OldVignettePath);
            AssetDatabase.SaveAssets();

            WireLanternPrefab(overheatStarted, overheatEnded);
            SetUpBoot(memory, overheatStarted, overheatEnded);
            Debug.Log("[HudSetup] F1-11 HUD set up.");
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

        /// <summary>
        /// Import settings for the Unity AI art in UI/HUD/Art: UI sprites capped at 512 px (the
        /// photo and the full-screen vignette at 1024) so the Web download stays small.
        /// </summary>
        private static void ConfigureArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var fullScreen = path.EndsWith("TEX_HudDangerVignette.png") || path.EndsWith("SPR_HudMemoryPhoto.png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = fullScreen ? 1024 : 512;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        /// <summary>Gives each item definition its ink-drawn icon (shown on the luggage tag).</summary>
        private static void AssignItemIcons()
        {
            foreach (var (itemPath, iconName) in ItemIcons)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(itemPath);
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/" + iconName + ".png");
                if (item == null || icon == null)
                {
                    Debug.LogWarning($"[HudSetup] Missing item or icon: {itemPath} / {iconName}");
                    continue;
                }

                var so = new SerializedObject(item);
                so.FindProperty("_icon").objectReferenceValue = icon;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void WireLanternPrefab(GameEvent started, GameEvent ended)
        {
            var contents = PrefabUtility.LoadPrefabContents(TomasPrefabPath);
            try
            {
                var lantern = contents.GetComponent<LanternController>();
                if (lantern == null)
                {
                    Debug.LogError("[HudSetup] PFB_TomasPreview has no LanternController.");
                    return;
                }

                var so = new SerializedObject(lantern);
                so.FindProperty("_overheatStarted").objectReferenceValue = started;
                so.FindProperty("_overheatEnded").objectReferenceValue = ended;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contents, TomasPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void SetUpBoot(GameEventString memory, GameEvent overheatStarted, GameEvent overheatEnded)
        {
            var alreadyOpen = EditorSceneManager.GetSceneByPath(BootScenePath);
            var boot = alreadyOpen.isLoaded ? alreadyOpen : EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);

            GameObject? hud = null;
            DebugSavePanel? debugPanel = null;
            foreach (var root in boot.GetRootGameObjects())
            {
                if (root.name == HudObjectName)
                    hud = root;
                debugPanel ??= root.GetComponent<DebugSavePanel>();
            }

            if (hud == null)
            {
                hud = new GameObject(HudObjectName);
                EditorSceneManager.MoveGameObjectToScene(hud, boot);
            }

            var document = hud.GetComponent<UIDocument>() ?? hud.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(HudPanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudUxmlPath);

            var panel = hud.GetComponent<HudPanel>() ?? hud.AddComponent<HudPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_thoughtEvent").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEventString>(ThoughtEventPath);
            so.FindProperty("_checkpointEvent").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEvent>(SaveSystemSetup.CheckpointEventPath);
            so.FindProperty("_memoryEvent").objectReferenceValue = memory;
            so.FindProperty("_lanternOverheatStarted").objectReferenceValue = overheatStarted;
            so.FindProperty("_lanternOverheatEnded").objectReferenceValue = overheatEnded;
            so.FindProperty("_memoryDuration").floatValue = 4.5f; // the polaroid needs time to develop
            so.ApplyModifiedPropertiesWithoutUndo();

            if (debugPanel != null)
            {
                var debugSo = new SerializedObject(debugPanel);
                debugSo.FindProperty("_memoryRecovered").objectReferenceValue = memory;
                debugSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);
            if (!alreadyOpen.isLoaded)
                EditorSceneManager.CloseScene(boot, removeScene: true);
        }
    }
}
