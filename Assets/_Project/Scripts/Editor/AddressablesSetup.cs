#nullable enable

using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace Aurora.Editor
{
    /// <summary>
    /// One-off, idempotent setup for Addressables (F1-02 spec item 5: ISceneService loads
    /// ala scenes via Addressables.LoadSceneAsync, grouped by ala). Creates the default
    /// settings if missing and marks the given scenes addressable, keyed by their own
    /// filename so `Addressables.LoadSceneAsync("SceneName", ...)` works exactly like the
    /// old bare SceneManager name did.
    /// </summary>
    public static class AddressablesSetup
    {
        private const string CoreGroupName = "Core";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string SharedGroupName = "Shared";

        // Assets that scenes of several groups use. Without an entry of their own, Addressables
        // copies them into every bundle (Build Report > Duplicate Assets lists new candidates).
        private static readonly string[] SharedAssetPaths =
        {
            "Assets/_Project/UI/Themes/Aurora.tss",
            "Assets/_Project/UI/Fonts/CormorantGaramond-Medium.ttf",
            "Assets/_Project/UI/Fonts/CormorantGaramond-Bold.ttf",
            "Assets/_Project/UI/Prompts/USS_Prompts.uss",
            "Assets/_Project/UI/HUD/Art/SPR_ItemBrassKey.png",
            "Assets/_Project/UI/Menu/Art/TEX_MenuNight.png",
            "Assets/_Project/UI/Menu/Art/TEX_MenuFacade.png",
            "Assets/_Project/UI/Menu/Art/TEX_MenuWindows.png",
            "Assets/_Project/Audio/Ambience/AMB_Menu_Night_Loop.wav",
            "Assets/_Project/Audio/SFX/SFX_Light_Click.wav",
            "Assets/_Project/Audio/SFX/SFX_Reception_Bell.wav",
            "Assets/_Project/Data/Audio/SO_MusicCue_Reception.asset",
            "Assets/_Project/Data/Audio/SO_AmbienceCue_Corridor.asset",
        };

        [MenuItem("Aurora/Addressables/Initialize")]
        public static void Initialize()
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (settings == null)
            {
                Debug.LogError("[AddressablesSetup] Could not create/load AddressableAssetSettings.");
                return;
            }

            var coreGroup = GetOrCreateGroup(settings, CoreGroupName);
            AddSceneAsAddressable(settings, MainMenuScenePath, coreGroup);
            ShareAssets(settings);

            AssetDatabase.SaveAssets();
            Debug.Log("[AddressablesSetup] Initialize complete.");
        }

        private static void ShareAssets(AddressableAssetSettings settings)
        {
            var group = GetOrCreateGroup(settings, SharedGroupName);
            foreach (var path in SharedAssetPaths)
            {
                var guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid))
                    Debug.LogError($"[AddressablesSetup] Shared asset not found: {path}");
                else
                    settings.CreateOrMoveEntry(guid, group);
            }
        }

        public static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, string groupName)
        {
            var existing = settings.groups.FirstOrDefault(g => g != null && g.Name == groupName);
            if (existing != null)
                return existing;

            return settings.CreateGroup(groupName, false, false, true, null,
                typeof(UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema),
                typeof(UnityEditor.AddressableAssets.Settings.GroupSchemas.ContentUpdateGroupSchema));
        }

        public static void AddSceneAsAddressable(AddressableAssetSettings settings, string scenePath, AddressableAssetGroup group)
        {
            var guid = AssetDatabase.AssetPathToGUID(scenePath);
            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogError($"[AddressablesSetup] Scene not found: {scenePath}");
                return;
            }

            var entry = settings.CreateOrMoveEntry(guid, group);
            entry.address = System.IO.Path.GetFileNameWithoutExtension(scenePath);
        }
    }
}
