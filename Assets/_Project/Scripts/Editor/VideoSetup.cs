#nullable enable

using System.Linq;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F4-05 Video": the profile with brightness and grain, the global Volume on Boot and the
    /// brightness screen. Idempotent.
    /// </summary>
    public static class VideoSetup
    {
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string Folder = "Assets/_Project/Data/Video";
        private const string ProfilePath = Folder + "/SO_VideoProfile.asset";

        [MenuItem("Aurora/Setup/F4-05 Video")]
        public static void Run()
        {
            var profile = Profile();
            var open = SceneManager.GetSceneByPath(BootPath);
            var wasOpen = open.isLoaded;
            var scene = wasOpen ? open : EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Additive);

            DialogueSetup.GetOrAdd<BrightnessScreen>(Root(scene, "Menus") ?? throw new System.InvalidOperationException("Boot has no Menus"));
            var video = Root(scene, "Video");
            if (video == null)
            {
                video = new GameObject("Video");
                SceneManager.MoveGameObjectToScene(video, scene);
            }

            var volume = DialogueSetup.GetOrAdd<Volume>(video);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            DialogueSetup.GetOrAdd<VideoEffects>(video);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, removeScene: true);
            Debug.Log("[VideoSetup] F4-05 set up.");
        }

        private static GameObject? Root(Scene scene, string name) => scene.GetRootGameObjects().FirstOrDefault(o => o.name == name);

        /// <summary>Grain stays above zero here, or the build would leave its shader out.</summary>
        private static VolumeProfile Profile()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Video");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            var color = Override<ColorAdjustments>(profile);
            color.postExposure.Override(0f);
            var grain = Override<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.5f);
            grain.response.Override(0.8f);
            EditorUtility.SetDirty(color);
            EditorUtility.SetDirty(grain);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T Override<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var existing))
                return existing;
            var component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }
    }
}
