#nullable enable

using System;
using System.Linq;
using Aurora.Core;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F4-07 Touch": the on-screen pad and its option screens on Boot, its panel, and Android
    /// held to landscape. Idempotent.
    /// </summary>
    public static class TouchSetup
    {
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string Ui = "Assets/_Project/UI/";
        private const string PanelPath = Ui + "SO_TouchPanelSettings.asset";

        [MenuItem("Aurora/Setup/F4-07 Touch")]
        public static void Run()
        {
            ImportArt();
            var open = SceneManager.GetSceneByPath(BootPath);
            var wasOpen = open.isLoaded;
            var scene = wasOpen ? open : EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Additive);

            var menus = Root(scene, "Menus") ?? throw new InvalidOperationException("Boot has no Menus");
            DialogueSetup.GetOrAdd<TouchOptionsScreen>(menus);
            DialogueSetup.GetOrAdd<TouchLayoutScreen>(menus);

            var touch = Root(scene, "Touch");
            if (touch == null)
            {
                touch = new GameObject("Touch");
                SceneManager.MoveGameObjectToScene(touch, scene);
            }

            var document = DialogueSetup.GetOrAdd<UIDocument>(touch);
            document.panelSettings = Panel();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Ui + "Touch/UXML_Touch.uxml");
            var pad = DialogueSetup.GetOrAdd<TouchControls>(touch);
            pad.Configure(Event("SO_LanternOverheatStarted"), Event("SO_LanternOverheatEnded"));
            EditorUtility.SetDirty(pad);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, removeScene: true);

            HoldToLandscape();
            AssetDatabase.SaveAssets();
            Debug.Log("[TouchSetup] F4-07 set up.");
        }

        /// <summary>On the project's own settings: PlayerSettings would write to the active build profile (Web) instead.</summary>
        private static void HoldToLandscape()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("defaultScreenOrientation").intValue = 4; // auto rotation, between the two allowed below
            settings.FindProperty("allowedAutorotateToPortrait").boolValue = false;
            settings.FindProperty("allowedAutorotateToPortraitUpsideDown").boolValue = false;
            settings.FindProperty("allowedAutorotateToLandscapeLeft").boolValue = true;
            settings.FindProperty("allowedAutorotateToLandscapeRight").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings.targetObject);
        }

        private static void ImportArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Ui + "Touch/Art" }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; // UI Toolkit draws the mesh: a tight one shows bits of its atlas neighbours
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        /// <summary>One panel pixel is one screen pixel: TouchLayout measures the real screen. Over the HUD, under the conversations.</summary>
        private static PanelSettings Panel()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>(Ui + "SO_HUDPanelSettings.asset"));
                AssetDatabase.CreateAsset(panel, PanelPath);
            }

            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = 1f;
            panel.sortingOrder = 3;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        private static GameEvent Event(string name) => AssetDatabase.LoadAssetAtPath<GameEvent>($"Assets/_Project/Data/Events/{name}.asset");

        private static GameObject? Root(Scene scene, string name) => scene.GetRootGameObjects().FirstOrDefault(o => o.name == name);
    }
}
