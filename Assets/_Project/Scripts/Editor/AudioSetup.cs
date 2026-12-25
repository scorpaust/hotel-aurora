#nullable enable

using System.Linq;
using Aurora.Audio;
using Aurora.Hotel;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F4-03 Audio": import settings of music and ambience, one cue per clip, the
    /// AudioDirector on Boot and the sound of the sandbox rooms. Idempotent. A clip that does not exist
    /// is skipped, so it can run again after each new one. AuroraMixer.mixer itself was made once in the
    /// Editor (Unity has no public API to build a mixer).
    /// </summary>
    public static class AudioSetup
    {
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string MixerPath = "Assets/_Project/Audio/AuroraMixer.mixer";
        private const string MusicFolder = "Assets/_Project/Audio/Music";
        private const string AmbienceFolder = "Assets/_Project/Audio/Ambience";
        private const string CueFolder = "Assets/_Project/Data/Audio/";
        private const string RoomFolder = "Assets/_Project/Data/Rooms";

        [MenuItem("Aurora/Setup/F4-03 Audio")]
        public static void Run()
        {
            ImportLongClips();
            SetUpBoot();
            SetUpRooms();
            AssetDatabase.SaveAssets();
            Debug.Log("[AudioSetup] F4-03 audio set up.");
        }

        private static void ImportLongClips()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder, AmbienceFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                // For the Web, which cannot stream: a short ambience is decoded whole, so its loop has no gap;
                // music is too long for that (seconds of waiting, tens of MB) and plays as it is read.
                var webLoadType = path.StartsWith(AmbienceFolder) ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
                if (importer.defaultSampleSettings.loadType == webLoadType && importer.loadInBackground && IsStreamed(importer, "Standalone") && IsStreamed(importer, "Android"))
                    continue; // already set up: reimporting every clip takes minutes

                importer.loadInBackground = true;
                var settings = importer.defaultSampleSettings;
                settings.loadType = webLoadType;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.55f;
                settings.preloadAudioData = false;
                importer.defaultSampleSettings = settings;
                settings.loadType = AudioClipLoadType.Streaming;
                importer.SetOverrideSampleSettings("Standalone", settings);
                importer.SetOverrideSampleSettings("Android", settings);
                importer.SaveAndReimport();
            }
        }

        private static bool IsStreamed(AudioImporter importer, string platform) =>
            importer.ContainsSampleSettingsOverride(platform)
            && importer.GetOverrideSampleSettings(platform).loadType == AudioClipLoadType.Streaming;

        private static MusicCueDefinition? Cue(string id, string clipPath, float volume)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip == null)
                return null;

            var cue = DialogueSetup.GetOrCreate<MusicCueDefinition>($"{CueFolder}SO_{id}.asset");
            cue.Configure(id, clip, volume);
            EditorUtility.SetDirty(cue);
            return cue;
        }

        private static MusicCueDefinition? Music(string name, float volume) =>
            Cue($"MusicCue_{name}", $"{MusicFolder}/MUS_{name}_Loop.ogg", volume);

        private static MusicCueDefinition? Ambience(string name, float volume) =>
            Cue($"AmbienceCue_{name}", $"{AmbienceFolder}/AMB_{name}_Loop.ogg", volume);

        private static void SetUpBoot()
        {
            var open = SceneManager.GetSceneByPath(BootPath);
            var wasOpen = open.isLoaded;
            var boot = wasOpen ? open : EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Additive);

            var go = boot.GetRootGameObjects().FirstOrDefault(r => r.name == "Audio");
            if (go == null)
            {
                go = new GameObject("Audio");
                SceneManager.MoveGameObjectToScene(go, boot);
            }

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            AudioMixerGroup Group(string path) => mixer.FindMatchingGroups(path)[0];
            DialogueSetup.GetOrAdd<AudioDirector>(go).Configure(mixer, Group("Master/Music"), Group("Master/World/SFX"), Group("Master/World/Ambience"),
                Music("Menu", 0.5f), Music("Tension", 0.55f), Music("Chase", 1f), Music("Boss", 0.8f), Music("Memory", 0.6f));

            foreach (var menus in boot.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MenuSounds>(true)))
                menus.GetComponent<AudioSource>().outputAudioMixerGroup = Group("Master/UI");

            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);
            if (!wasOpen)
                EditorSceneManager.CloseScene(boot, removeScene: true);
        }

        /// <summary>The sandbox stands in for the reception, the first wing: every room plays its theme.</summary>
        private static void SetUpRooms()
        {
            // Louder than the menu's: it opens softly and low, and small speakers lose most of it.
            var theme = Music("Reception", 0.8f);
            var corridor = Ambience("Corridor", 0.5f);
            var hall = Ambience("Hall", 0.5f);
            var service = Ambience("Service", 0.5f);
            var electrical = Cue("AmbienceCue_Electrical", "Assets/_Project/Audio/SFX/SFX_Light_Buzz_Loop.wav", 0.12f);

            foreach (var guid in AssetDatabase.FindAssets("t:RoomDefinition", new[] { RoomFolder }))
            {
                var room = AssetDatabase.LoadAssetAtPath<RoomDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (room.name.EndsWith("_Example"))
                    continue;
                room.ConfigureSound(theme, room.name switch
                {
                    "SO_HE_Electrical" => electrical,
                    "SO_RoomA" or "SO_HE_Mirror" or "SO_HE_Voices" => hall,
                    "SO_ToolRoom" or "SO_HE_Lift" or "SO_ChaseRoom2" or "SO_ChaseRoom3" => service,
                    _ => corridor
                });
                EditorUtility.SetDirty(room);
            }
        }
    }
}
