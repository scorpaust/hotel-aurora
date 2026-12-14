#nullable enable

using System.IO;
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
    /// "Aurora/Setup/F1-11 HUD": creates the HUD's events and vignette texture, puts the HUD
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
        private const string VignettePath = "Assets/_Project/UI/HUD/TEX_Vignette.png";
        private const string LanternSpritePath = "Assets/_Project/Art/Sprites/SPR_HandheldLantern.png";
        private const string TomasPrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";

        [MenuItem("Aurora/Setup/F1-11 HUD")]
        public static void Run()
        {
            var memory = GetOrCreate<GameEventString>(MemoryEventPath);
            var overheatStarted = GetOrCreate<GameEvent>(OverheatStartedPath);
            var overheatEnded = GetOrCreate<GameEvent>(OverheatEndedPath);
            var vignette = GetOrCreateVignette();
            AssetDatabase.SaveAssets();

            WireLanternPrefab(overheatStarted, overheatEnded);
            SetUpBoot(memory, overheatStarted, overheatEnded, vignette);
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

        /// <summary>White radial ramp (clear centre, opaque edges); USS tints it --aurora-blood.</summary>
        private static Texture2D GetOrCreateVignette()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(VignettePath);
            if (existing != null)
                return existing;

            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f) / size * 2f - 1f;
                    var dy = (y + 0.5f) / size * 2f - 1f;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Sqrt(2f);
                    var alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, distance));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 200f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(VignettePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(VignettePath);

            var importer = (TextureImporter)AssetImporter.GetAtPath(VignettePath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(VignettePath);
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

        private static void SetUpBoot(GameEventString memory, GameEvent overheatStarted, GameEvent overheatEnded, Texture2D vignette)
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
            so.FindProperty("_lanternIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(LanternSpritePath);
            so.FindProperty("_vignetteTexture").objectReferenceValue = vignette;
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
