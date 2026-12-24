#nullable enable

using System.Collections.Generic;
using System.Linq;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using Aurora.Narrative;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UIElements;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F4-04 Cutscenes": the CutscenePanel on Boot, the draft of the arrival at the Aurora (Timeline,
    /// animation, window sprites) and the sandbox's "CutscenePlayground": a small room whose far end starts it, and
    /// its stage. Idempotent; rebuilds only its own objects and assets. The real arrival belongs to F5-01.
    /// </summary>
    public static class CutsceneSetup
    {
        private const string RootName = "CutscenePlayground";
        private const string RoomId = "CS_Gate";
        private const float RoomX = 700f;
        private const float StageX = 780f;
        private const float DoorInX = 14f; // RoomA local x

        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string DataFolder = "Assets/_Project/Data/Cutscenes/";
        private const string AnimationFolder = "Assets/_Project/Animations/Cutscenes";
        private const string MenuArt = "Assets/_Project/UI/Menu/Art/";
        private const string Sfx = "Assets/_Project/Audio/SFX/";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private const float Length = 28f;
        private const float WalkFrom = 3.5f;
        private const float WalkTo = 11f;
        private const float WalkFrame = 1f / 6f; // a foot down every third frame: with StepEvery
        private const float MusicFrom = 14.5f;
        private const float AllLit = 20f;
        private const float BlackFrom = 25f;
        private const float Silence = 26.2f;
        private const int LastWindow = 3; // right over the door, over his head
        private const float StepEvery = 0.5f;

        // The whole hotel over a small boy, his feet clear of the lower bar.
        private const float WideSize = 4.5f;
        private const float WideY = -1.35f;

        /// <summary>
        /// When each window (MenusSetup.Windows) lights up: one alone, a wait, then faster and faster, a
        /// silence, and the last one over the door. Never more than three in a second.
        /// </summary>
        private static readonly float[] LightTimes = { 12.5f, 14.5f, 15.3f, 21f, 16f, 16.6f, 17.1f, 17.5f, 17.9f, 18.3f, 18.7f, 19.1f, 19.5f };

        private static readonly Color WallColor = new(0.24f, 0.24f, 0.27f);
        private static readonly Color MarkColor = new(1f, 0.89f, 0.64f); // --aurora-light

        [MenuItem("Aurora/Setup/F4-04 Cutscenes")]
        public static void Run()
        {
            SetUpBoot();
            AddressablesSetup.Initialize(); // the facade is now used by two groups
            if (!RoomPlaygroundBuilder.TryPrepareSandboxScene())
                return;

            var definition = DialogueSetup.GetOrCreate<CutsceneDefinition>(DataFolder + "SO_Cutscene_Arrival.asset");
            var windows = CreateWindowSprites();
            var clip = CreateAnimation(windows.Length);
            var timeline = CreateTimeline(clip);
            definition.Configure("chegada", timeline, playsOnce: true);
            EditorUtility.SetDirty(definition);
            DialogueSetup.RegisterFlag(definition.SeenFlag, "F4-04 arrival at the Aurora, already seen.");
            AssetDatabase.SaveAssets();

            BuildPlayground(definition, timeline, windows);
            FlagKeysGenerator.Generate();
            Debug.Log("[CutsceneSetup] F4-04 cutscenes set up.");
        }

        private static void SetUpBoot()
        {
            var open = SceneManager.GetSceneByPath(BootPath);
            var wasOpen = open.isLoaded;
            var boot = wasOpen ? open : EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Additive);
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_DialoguePanelSettings.asset");
            var panel = DialogueSetup.SetUpDocument(boot, "Cutscene", settings, "Assets/_Project/UI/Cutscene/UXML_Cutscene.uxml");
            var so = new SerializedObject(DialogueSetup.GetOrAdd<CutscenePanel>(panel));
            so.FindProperty("_speakers").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<SpeakerCatalog>("Assets/_Project/Data/Narrative/SO_SpeakerCatalog.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);
            if (!wasOpen)
                EditorSceneManager.CloseScene(boot, removeScene: true);
        }

        private static AudioClip? Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        /// <summary>The menu's lit windows, one sprite each, cut from the texture that has them all lit.</summary>
        private static Sprite[] CreateWindowSprites()
        {
            const string path = "Assets/_Project/Art/Sprites/SPR_AuroraWindows.asset";
            var existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
            if (existing.Length == MenusSetup.Windows.Length)
                return existing;

            AssetDatabase.DeleteAsset(path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuArt + "TEX_MenuWindows.png");
            var sprites = new Sprite[MenusSetup.Windows.Length];
            for (var i = 0; i < sprites.Length; i++)
            {
                var window = MenusSetup.Windows[i];
                var rect = new Rect(window.x, texture.height - window.yMax, window.width, window.height);
                sprites[i] = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                sprites[i].name = $"SPR_AuroraWindow_{i:00}";
                if (i == 0)
                    AssetDatabase.CreateAsset(sprites[i], path);
                else
                    AssetDatabase.AddObjectToAsset(sprites[i], path);
            }

            AssetDatabase.SaveAssets();
            return sprites;
        }

        private static void SetCurve(AnimationClip clip, string path, System.Type type, string property, params (float time, float value)[] keys)
        {
            var curve = new AnimationCurve(keys.Select(k => new Keyframe(k.time, k.value, 0f, 0f)).ToArray());
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);
        }

        private static void SetLine(AnimationClip clip, string path, string property, params (float time, float value)[] keys) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property),
                AnimationCurve.Linear(keys[0].time, keys[0].value, keys[1].time, keys[1].value));

        private static AnimationClip CreateAnimation(int windowCount)
        {
            if (!AssetDatabase.IsValidFolder(AnimationFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Animations", "Cutscenes");
            var path = AnimationFolder + "/ANI_Cutscene_Arrival.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            clip.frameRate = 60f;

            // It looks up with him, waits for every window, and only then comes closer.
            SetCurve(clip, "Camera", typeof(Camera), "orthographic size", (0f, WideSize), (AllLit, WideSize), (Length, 3.6f));
            SetCurve(clip, "Camera", typeof(Transform), "m_LocalPosition.x", (0f, 0f), (Length, 0f));
            SetCurve(clip, "Camera", typeof(Transform), "m_LocalPosition.y", (0f, WideY), (WalkTo, WideY), (LightTimes[0], -0.9f), (AllLit, -0.9f), (Length, -1.8f));
            SetCurve(clip, "Camera", typeof(Transform), "m_LocalPosition.z", (0f, -10f), (Length, -10f));

            // From the road on the left up to the foot of the steps, a little smaller as he goes.
            SetLine(clip, "Tomas", "m_LocalPosition.x", (WalkFrom, -5.1f), (WalkTo, -0.35f));
            SetLine(clip, "Tomas", "m_LocalPosition.y", (WalkFrom, -4.75f), (WalkTo, -4.35f));
            SetLine(clip, "Tomas", "m_LocalPosition.z", (WalkFrom, 0f), (WalkTo, 0f));
            foreach (var axis in new[] { "x", "y" })
                SetLine(clip, "Tomas", $"m_LocalScale.{axis}", (WalkFrom, 1.9f), (WalkTo, 1.5f));
            SetLine(clip, "Tomas", "m_LocalScale.z", (WalkFrom, 1f), (WalkTo, 1f));

            // He comes out of the mist at the edge of the picture.
            SetCurve(clip, "Tomas", typeof(SpriteRenderer), "m_Color.a", (0f, 0f), (WalkFrom, 0f), (WalkFrom + 1.4f, 1f));

            var frames = AssetDatabase.LoadAllAssetsAtPath("Assets/Assets/Sprites/Tomas.png").OfType<Sprite>().ToDictionary(s => s.name);
            var keys = new List<ObjectReferenceKeyframe>();
            var frame = 0;
            for (var time = 0f; time < WalkTo; time += WalkFrame)
                keys.Add(new ObjectReferenceKeyframe { time = time, value = frames[$"Tomas_Walk_{frame++ % 6}"] });
            for (var time = WalkTo; time < Length; time += 0.6f)
                keys.Add(new ObjectReferenceKeyframe { time = time, value = frames[$"Tomas_Idle_{frame++ % 2}"] });
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("Tomas", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());

            for (var i = 0; i < windowCount; i++)
            {
                var lit = LightTimes[i];
                SetCurve(clip, $"Window_{i:00}", typeof(SpriteRenderer), "m_Color.a", (0f, 0f), (lit, 0f), (lit + 0.25f, 1f));
            }

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static TimelineAsset CreateTimeline(AnimationClip animation)
        {
            const string path = DataFolder + "TL_Cutscene_Arrival.playable";
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);
            if (timeline == null)
            {
                timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                AssetDatabase.CreateAsset(timeline, path);
            }

            foreach (var track in timeline.GetRootTracks().ToArray())
                timeline.DeleteTrack(track);
            timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            timeline.fixedDuration = Length;

            var picture = timeline.CreateTrack<AnimationTrack>("Picture").CreateClip(animation);
            picture.start = 0;
            picture.duration = Length;

            var fade = timeline.CreateTrack<CutsceneFadeTrack>("Fade");
            Fade(fade, 0f, 2.5f, 0f, 2.2f);
            Fade(fade, BlackFrom, Length - BlackFrom, 1.2f, 0f);

            var line = timeline.CreateTrack<CutsceneSubtitleTrack>("Subtitles").CreateClip<CutsceneSubtitleClip>();
            line.start = 21.8f;
            line.duration = 3.5f;
            ((CutsceneSubtitleClip)line.asset).LineKey = "cena.chegada.convite";

            Sound(timeline.CreateTrack<CutsceneSoundTrack>("Wind"), 0f, Silence, Clip("Assets/_Project/Audio/Ambience/AMB_Menu_Night_Loop.wav"), 0.35f, 1.5f, 1.2f);
            Sound(timeline.CreateTrack<CutsceneSoundTrack>("Music"), MusicFrom, Silence - MusicFrom, Clip("Assets/_Project/Audio/Music/MUS_Menu_Loop.ogg"), 0.3f, 3f, 1.2f);
            var foley = timeline.CreateTrack<CutsceneSoundTrack>("Foley");
            var step = 0;
            for (var time = WalkFrom + 0.5f; time < WalkTo; time += StepEvery, step++)
                Sound(foley, time, 0.2f, Clip($"{Sfx}SFX_Footstep_Run_{step % 5 + 1:00}.wav"), Mathf.Lerp(0.6f, 1f, (time - WalkFrom) / 4f));
            for (var i = 0; i < MenusSetup.Windows.Length; i++)
                Sound(foley, LightTimes[i], 0.2f, Clip($"{Sfx}SFX_Light_Click.wav"), i == LastWindow ? 0.9f : 0.6f);
            Sound(foley, Silence + 0.1f, 1.7f, Clip($"{Sfx}SFX_Reception_Bell.wav"), 0.7f);

            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();
            return timeline;
        }

        private static void Fade(TrackAsset track, float start, float duration, float easeIn, float easeOut)
        {
            var clip = track.CreateClip<CutsceneFadeClip>();
            clip.start = start;
            clip.duration = duration;
            clip.easeInDuration = easeIn;
            clip.easeOutDuration = easeOut;
        }

        /// <summary>With eases it loops for its whole length; without them it is heard once.</summary>
        private static void Sound(TrackAsset track, float start, float duration, AudioClip? sound, float volume, float easeIn = 0f, float easeOut = 0f)
        {
            var clip = track.CreateClip<CutsceneSoundClip>();
            clip.start = start;
            clip.duration = duration;
            clip.easeInDuration = easeIn;
            clip.easeOutDuration = easeOut;
            var asset = (CutsceneSoundClip)clip.asset;
            asset.Sound = sound;
            asset.Volume = volume;
            asset.Loop = easeIn > 0f;
        }

        private static void BuildPlayground(CutsceneDefinition definition, TimelineAsset timeline, Sprite[] windows)
        {
            var existing = GameObject.Find(RootName);
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject(RootName).transform;
            BuildRoom(root, definition);
            BuildStage(root, definition, timeline, windows);

            var sandbox = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sandbox);
            EditorSceneManager.SaveScene(sandbox);
        }

        private static void BuildRoom(Transform root, CutsceneDefinition definition)
        {
            var roomDefinition = RoomPlaygroundBuilder.CreateRoomDefinition(RoomId, $"{RoomId} (F4-04)");
            RoomPlaygroundBuilder.CreateRoom(roomDefinition, new Vector2(RoomX, 0f), "Spawn_" + RoomId, WallColor, out var room);
            room.transform.SetParent(root);
            room.GetComponent<Room>().SetMinVisibleHalfWidth(5.7f);
            room.GetComponentsInChildren<RoomSpawnPoint>().First().transform.localPosition = new Vector3(2f, 0.78f, 0f);

            RoomPlaygroundBuilder.CreateConnectionZoneAt(root, "Door_ToCutscenePlayground", new Vector2(RoomPlaygroundBuilder.PlaygroundOriginX + DoorInX, 1.3f))
                .Configure(RoomConnectionType.Door, new RoomDestination(RoomId, "Spawn_" + RoomId));
            RoomPlaygroundBuilder.CreateConnectionZoneAt(room.transform, "Door_Back", new Vector2(0.5f, 1.3f))
                .Configure(RoomConnectionType.Door, new RoomDestination("RoomA", "Spawn_A"));

            var size = new Vector2(1.2f, 1.6f);
            var trigger = new GameObject("Trigger_Arrival");
            trigger.transform.SetParent(room.transform, false);
            trigger.transform.localPosition = new Vector3(7f, 1.5f, 0f);
            var box = trigger.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", trigger.transform, Vector2.zero, size, MarkColor, 0.25f);
            trigger.AddComponent<CutsceneTrigger>().Configure(definition);
        }

        private static void BuildStage(Transform root, CutsceneDefinition definition, TimelineAsset timeline, Sprite[] windows)
        {
            var stage = new GameObject("Stage_Arrival");
            stage.transform.SetParent(root, false);
            stage.transform.localPosition = new Vector3(StageX, 0f, 0f);
            var set = new GameObject("Set").transform;
            set.SetParent(stage.transform, false);

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(set, false);
            camera.transform.localPosition = new Vector3(0f, WideY, -10f);
            camera.orthographic = true;
            camera.orthographicSize = WideSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.depth = 50f; // over the game's own (ActiveCameraResolver)

            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            SpriteRenderer Picture(string name, Sprite sprite, Vector2 position, int order)
            {
                var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(set, false);
                renderer.transform.localPosition = position;
                renderer.sprite = sprite;
                renderer.sharedMaterial = unlit;
                renderer.sortingOrder = order;
                return renderer;
            }

            Picture("Night", AssetDatabase.LoadAssetAtPath<Sprite>(MenuArt + "TEX_MenuNight.png"), Vector2.zero, 0).transform.localScale = Vector3.one * 1.1f; // 21:9 too
            Picture("Facade", AssetDatabase.LoadAssetAtPath<Sprite>(MenuArt + "TEX_MenuFacade.png"), Vector2.zero, 1);
            for (var i = 0; i < windows.Length; i++)
            {
                var centre = MenusSetup.Windows[i].center;
                Picture($"Window_{i:00}", windows[i], new Vector2(centre.x - 512f, 512f - centre.y) / 100f, 2).color = new Color(1f, 1f, 1f, 0f);
            }

            var tomas = AssetDatabase.LoadAllAssetsAtPath("Assets/Assets/Sprites/Tomas.png").OfType<Sprite>().First(s => s.name == "Tomas_Walk_0");
            var silhouette = Picture("Tomas", tomas, new Vector2(-5.1f, -4.75f), 3);
            silhouette.color = new Color(0.16f, 0.17f, 0.19f, 0f);

            var animator = set.gameObject.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var director = stage.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.playableAsset = timeline;
            foreach (var track in timeline.GetRootTracks())
            {
                if (track is AnimationTrack)
                    director.SetGenericBinding(track, animator);
                else if (track is CutsceneSoundTrack)
                    director.SetGenericBinding(track, Source(stage, track));
            }

            stage.AddComponent<CutsceneStage>().Configure(definition, set.gameObject);
            set.gameObject.SetActive(false);
        }

        /// <summary>It holds its track's first sound already: AudioDirector tells music and ambience by the clip's name.</summary>
        private static AudioSource Source(GameObject stage, TrackAsset track)
        {
            var source = stage.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.clip = (track.GetClips().First().asset as CutsceneSoundClip)?.Sound;
            return source;
        }
    }
}
