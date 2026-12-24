#nullable enable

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
    /// "Aurora/Setup/F4-01 Menus": imports the menu art, puts the system menus on Boot (one document over
    /// the overlay layer) and the main menu on the MainMenu scene. Idempotent; touches only its own objects.
    /// </summary>
    public static class MenusSetup
    {
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string MainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string MenuFolder = "Assets/_Project/UI/Menu/";
        private const string Sfx = "Assets/_Project/Audio/SFX/";
        private const string AmbiencePath = "Assets/_Project/Audio/Ambience/AMB_Menu_Night_Loop.wav";

        /// <summary>Over the backpack and the book (0), under the caught screen (100).</summary>
        private const int MenusSortingOrder = 50;

        /// <summary>Lit windows of TEX_MenuWindows, in pixels from its top-left corner, in lighting order.</summary>
        internal static readonly Rect[] Windows =
        {
            new(199, 477, 60, 78),
            new(632, 399, 57, 77),
            new(179, 775, 65, 98),
            new(486, 552, 51, 69),
            new(711, 630, 57, 74),
            new(489, 249, 45, 56),
            new(331, 548, 59, 77),
            new(531, 326, 61, 77),
            new(768, 556, 58, 76),
            new(254, 628, 61, 79),
            new(444, 249, 45, 56),
            new(537, 553, 50, 67),
            new(534, 249, 45, 56)
        };

        [MenuItem("Aurora/Setup/F4-01 Menus")]
        public static void Run()
        {
            ImportArt();
            ImportAmbience();
            SetUpBoot();
            SetUpMainMenu();
            AssetDatabase.SaveAssets();
            Debug.Log("[MenusSetup] F4-01 menus set up.");
        }

        private static AudioClip? Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sfx}{name}.wav");

        private static void ImportArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MenuFolder + "Art" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = path.EndsWith("TEX_MenuNight.png") ? 2048 : path.Contains("TEX_") || path.EndsWith("SPR_MenuFrame.png") ? 1024 : path.EndsWith("SPR_MenuTab.png") ? 512 : 256;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        private static void ImportAmbience()
        {
            if (AssetImporter.GetAtPath(AmbiencePath) is not AudioImporter importer)
                return;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        private static void SetUpBoot() => EditScene(BootPath, boot =>
        {
            var overlay = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_OverlayPanelSettings.asset");
            var menus = DialogueSetup.SetUpDocument(boot, "Menus", overlay, MenuFolder + "UXML_Menus.uxml");
            menus.GetComponent<UIDocument>().sortingOrder = MenusSortingOrder;
            var audio = DialogueSetup.GetOrAdd<AudioSource>(menus);
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            DialogueSetup.GetOrAdd<MenuSounds>(menus).Configure(
                Enumerable.Range(1, 3).Select(i => Clip($"SFX_UI_Move_{i:00}")).Where(c => c != null).Select(c => c!).ToArray(),
                Clip("SFX_UI_Confirm"), Clip("SFX_UI_Back"), Clip("SFX_UI_Tab"));
            DialogueSetup.GetOrAdd<SettingsApplier>(menus);
            DialogueSetup.GetOrAdd<LoadingCurtain>(menus);
            DialogueSetup.GetOrAdd<PauseScreen>(menus);
            DialogueSetup.GetOrAdd<OptionsScreen>(menus);
            DialogueSetup.GetOrAdd<SlotsScreen>(menus).Configure(
                AssetDatabase.LoadAssetAtPath<GuestBookCatalog>("Assets/_Project/Data/SO_GuestBookCatalog.asset"));
            DialogueSetup.GetOrAdd<ConfirmScreen>(menus);
            DialogueSetup.GetOrAdd<CreditsScreen>(menus);
        });

        private static void SetUpMainMenu() => EditScene(MainMenuPath, scene =>
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_MainMenuPanelSettings.asset");
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/_Project/UI/Themes/Aurora.tss");
            EditorUtility.SetDirty(settings);
            var menu = DialogueSetup.SetUpDocument(scene, "MainMenuUI", settings, MenuFolder + "UXML_MainMenu.uxml");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(menu); // the F1 placeholder
            DialogueSetup.GetOrAdd<AudioListener>(menu); // the game's listener is on its own camera, which is not here
            var sources = menu.GetComponents<AudioSource>().ToList();
            while (sources.Count < 2)
                sources.Add(menu.AddComponent<AudioSource>());
            foreach (var source in sources)
            {
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }

            sources[0].clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbiencePath);
            DialogueSetup.GetOrAdd<MainMenuScreen>(menu).Configure(Windows, sources[0], sources[1],
                Clip("SFX_Reception_Bell"), Clip("SFX_Light_Click"));
        });

        private static void EditScene(string path, System.Action<Scene> edit)
        {
            var open = SceneManager.GetSceneByPath(path);
            var wasOpen = open.isLoaded;
            var scene = wasOpen ? open : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            edit(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, removeScene: true);
        }
    }
}
