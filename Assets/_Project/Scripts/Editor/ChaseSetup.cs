#nullable enable

using System.Linq;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F3-02 Chase": the chase events, the caught screen on Boot and the
    /// ChasePlayground sub-tree of the sandbox. One long corridor (72 u at x=308) in three parts
    /// (corridor, lift lobby, service passage) so the camera can show the chaser behind Tomás the
    /// whole way; a door in RoomA leads in. Layout from the director: screwdriver at 5, start line
    /// at 9, a door to shut at 23, a lift gate to jam with the screwdriver at 42, a luggage
    /// trolley to knock over at 54, the way out at 69.5. Rebuilds only its own sub-tree.
    /// </summary>
    public static class ChaseSetup
    {
        private const string RootName = "ChasePlayground";
        private const string RoomId = "ChaseRoom";
        private const string SpawnId = "Spawn_Chase";
        private const string ChaseId = "teste";
        private const float OriginX = 308f;
        private const float RoomWidth = 72f;
        private const float DoorInX = 20f; // RoomA local x: free between the ghost passage and the stealth door
        private const float MinVisibleHalfWidth = 8f; // chaser starts 6 behind: always on screen at the start
        private const float Ground = 0.74f;
        private const string Sfx = "Assets/_Project/Audio/SFX/";
        private const string Sprites = "Assets/_Project/Art/Sprites/";
        private const string Events = "Assets/_Project/Data/Events/";
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string OverlayPanelSettingsPath = "Assets/_Project/UI/SO_OverlayPanelSettings.asset";
        private const string CaughtUxmlPath = "Assets/_Project/UI/Caught/UXML_Caught.uxml";
        private const string ScrewdriverPath = "Assets/_Project/Data/Items/SO_Item_Screwdriver.asset";
        private const string ThoughtEventPath = "Assets/_Project/Data/Events/SO_TomasThought.asset";
        private const string ZombiePrefabPath = "Assets/_Project/Prefabs/Characters/PFB_ZombiePreview.prefab";

        private static readonly string GateFlag = $"perseguicao.{ChaseId}.grade";
        private static readonly string PickUpFlag = $"perseguicao.{ChaseId}.chave_fendas";

        private static readonly Color CorridorColor = new(0.30f, 0.27f, 0.30f);
        private static readonly Color LobbyColor = new(0.34f, 0.30f, 0.26f);
        private static readonly Color ServiceColor = new(0.25f, 0.25f, 0.28f);
        private static readonly Color LightColor = new(1f, 0.89f, 0.64f); // --aurora-light
        private static readonly Color BrassColor = new(0.72f, 0.54f, 0.24f); // --aurora-brass
        private static readonly Color WoodColor = new(0.48f, 0.36f, 0.17f); // --aurora-brass-dim
        private static readonly Color MarkColor = new(0.11f, 0.09f, 0.08f); // --aurora-ink

        [MenuItem("Aurora/Setup/F3-02 Chase")]
        public static void Run()
        {
            var caught = DialogueSetup.GetOrCreate<GameEventString>($"{Events}SO_ChaseCaught.asset");
            var restarted = DialogueSetup.GetOrCreate<GameEvent>($"{Events}SO_ChaseRestarted.asset");
            DialogueSetup.RegisterFlag(GateFlag, "F3-02 test chase: lift gate jammed (cleared on every restart).");
            DialogueSetup.RegisterFlag(PickUpFlag, "F3-02 test chase: screwdriver picked up in the chase corridor.");
            DialogueSetup.RegisterFlag($"perseguicao.{ChaseId}.concluida", "F3-02 test chase: won.");
            DialogueSetup.RegisterFlag($"perseguicao.{ChaseId}.apanhado", "F3-02 test chase: times caught (dev telemetry).");
            DialogueSetup.RegisterFlag(ChaseSequence.TotalCaughtFlag, "Times caught in any chase: picks the hotel's line.");
            AssetDatabase.SaveAssets();

            SetUpBoot(caught, restarted);
            if (!RoomPlaygroundBuilder.TryPrepareSandboxScene())
                return;
            BuildPlayground(caught, restarted);
            Debug.Log("[ChaseSetup] F3-02 chase set up.");
        }

        private static AudioClip? Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sfx}{name}.wav");

        private static Sprite[] SpritesOf(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Sprites}{name}.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();

        private static void SetUpBoot(GameEventString caught, GameEvent restarted)
        {
            var open = SceneManager.GetSceneByPath(BootScenePath);
            var wasOpen = open.isLoaded;
            var boot = wasOpen ? open : EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);

            var go = DialogueSetup.SetUpDocument(boot, "Caught", AssetDatabase.LoadAssetAtPath<PanelSettings>(OverlayPanelSettingsPath), CaughtUxmlPath);
            go.GetComponent<UIDocument>().sortingOrder = 100; // above every other overlay
            DialogueSetup.GetOrAdd<CaughtPanel>(go).Configure(caught, restarted);
            EditorUtility.SetDirty(go);

            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);
            if (!wasOpen)
                EditorSceneManager.CloseScene(boot, removeScene: true);
        }

        private static void BuildPlayground(GameEventString caught, GameEvent restarted)
        {
            var existing = GameObject.Find(RootName);
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject(RootName).transform;
            var roomDefinition = RoomPlaygroundBuilder.CreateRoomDefinition(RoomId, "Chase Corridor (F3-02)");
            RoomPlaygroundBuilder.CreateRoom(roomDefinition, new Vector2(OriginX, 0f), SpawnId, CorridorColor, out var roomObject, RoomWidth);
            var room = roomObject.transform;
            room.SetParent(root);
            roomObject.GetComponent<Room>().SetMinVisibleHalfWidth(MinVisibleHalfWidth);
            var spawn = roomObject.GetComponentsInChildren<RoomSpawnPoint>().First();
            spawn.transform.localPosition = new Vector3(1.5f, 0.78f, 0f);

            // Three parts, told apart by the floor: corridor, lift lobby, service passage.
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Floor_Lobby", room, new Vector2(40f, 0.4f), new Vector2(20f, 1.6f), LobbyColor, 0.6f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Floor_Service", room, new Vector2(61f, 0.4f), new Vector2(22f, 1.6f), ServiceColor, 0.6f);
            Arch(room, "Arch_Lobby", 30f);
            Arch(room, "Arch_Service", 50f);

            var doorIn = RoomPlaygroundBuilder.CreateConnectionZoneAt(root, "Door_ToChaseRoom",
                new Vector2(RoomPlaygroundBuilder.PlaygroundOriginX + DoorInX, 1.3f));
            doorIn.Configure(RoomConnectionType.Door, new RoomDestination(RoomId, SpawnId));
            var doorBack = RoomPlaygroundBuilder.CreateConnectionZoneAt(room, "Door_Back", new Vector2(0.5f, 1.3f));
            doorBack.Configure(RoomConnectionType.Door, new RoomDestination("RoomA", "Spawn_A"));
            var doorOut = RoomPlaygroundBuilder.CreateConnectionZoneAt(room, "Door_Out", new Vector2(RoomWidth - 0.5f, 1.3f));
            doorOut.Configure(RoomConnectionType.Door, new RoomDestination("RoomA", "Spawn_A"));

            var screwdriver = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ScrewdriverPath);
            PickUp(room, 5f, screwdriver);

            var startLine = Marker(room, "Line_Start", 9f);
            var restartPoint = Marker(room, "Point_Restart", 10f);
            restartPoint.localPosition = new Vector3(10f, 0.78f, 0f);
            var finishLine = Marker(room, "Line_Finish", 69.5f);
            // The way out reads without HUD: a lit doorway at the end of the corridor.
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_ExitGlow", room, new Vector2(70.5f, Ground + 1.1f), new Vector2(1.6f, 2.2f), LightColor, 0.35f);
            Lamp(room, "Lamp_Exit", 70.5f, 2.2f, 1.1f);

            var thought = AssetDatabase.LoadAssetAtPath<GameEventString>(ThoughtEventPath);
            var door = Obstacle(room, "Obstacle_Door", 23f, "interact.chase.door", 3f, null, "SPR_ChaseDoor",
                new Vector2(0.6f, 1.1f), Clip("SFX_Door_Slam"), Clip("SFX_Door_Bang"), spentIsIdle: true);
            var gateMechanism = GateMechanism(room, 42f, screwdriver, thought);
            var gate = Obstacle(room, "Obstacle_LiftGate", 42f, "interact.chase.gate", 4f, gateMechanism, "SPR_ChaseLiftGate",
                new Vector2(0.7f, 1.2f), Clip("SFX_Gate_Jam"), Clip("SFX_Door_Bang"), spentIsIdle: true);
            var trolley = Obstacle(room, "Obstacle_Trolley", 54f, "interact.chase.trolley", 2f, null, "SPR_ChaseLuggageTrolley",
                new Vector2(0.8f, 0.7f), Clip("SFX_Trolley_Fall"), Clip("SFX_Trolley_Fall"), spentIsIdle: false);
            // Each obstacle is lit, so the eye goes to it before Beatriz says a word.
            Lamp(room, "Lamp_Door", 23f, 2.0f, 0.6f);
            Lamp(room, "Lamp_Gate", 42f, 2.0f, 0.6f);
            Lamp(room, "Lamp_Trolley", 54f, 2.0f, 0.6f);

            var chaser = CreateChaser(room);
            var sequenceGo = new GameObject("ChaseSequence");
            sequenceGo.transform.SetParent(room, false);
            var audio = sequenceGo.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            var sequence = sequenceGo.AddComponent<ChaseSequence>();
            sequence.Configure(ChaseId, chaser, new[] { door, gate, trolley }, startLine, restartPoint, finishLine, screwdriver, new[] { GateFlag });
            sequence.ConfigureLines(
                Enumerable.Range(1, 12).Select(i => $"hotel.caught.{i:00}").ToArray(),
                Enumerable.Range(1, 5).Select(i => $"beatriz.caught.{i:00}").ToArray());
            sequence.ConfigureFeedback(caught, restarted, audio, Clip("SFX_Chase_Stinger"), Clip("SFX_Caught"));

            var sandbox = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sandbox);
            EditorSceneManager.SaveScene(sandbox);
        }

        private static Transform Marker(Transform room, string name, float x)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(x, Ground, 0f);
            // Visible (rules.md §6) but quiet: a thin dark mark on the floor.
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, new Vector2(0f, 0.02f), new Vector2(0.06f, 0.04f), MarkColor, 1f);
            return go.transform;
        }

        private static void Arch(Transform room, string name, float x)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(x, Ground, 0f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Left", go.transform, new Vector2(-0.9f, 1.3f), new Vector2(0.2f, 2.6f), WoodColor, 1f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Right", go.transform, new Vector2(0.9f, 1.3f), new Vector2(0.2f, 2.6f), WoodColor, 1f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Top", go.transform, new Vector2(0f, 2.6f), new Vector2(2f, 0.2f), WoodColor, 1f);
        }

        private static void Lamp(Transform room, string name, float x, float height, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(x, Ground + height, 0f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, Vector2.zero, new Vector2(0.18f, 0.12f), BrassColor, 1f);
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = LightColor;
            light.intensity = 0.8f;
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = radius * 2.5f;
        }

        private static void PickUp(Transform room, float x, ItemDefinition item)
        {
            var go = new GameObject("PickUp_Screwdriver");
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(x, 1.0f, 0f);
            var size = new Vector2(0.4f, 0.4f);
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, Vector2.zero, size, BrassColor, 1f);
            go.AddComponent<PickUp>().Configure(item, PickUpFlag);
        }

        private static ChaseObstacle Obstacle(Transform room, string name, float x, string verbKey, float delay, Mechanism? mechanism,
            string spriteName, Vector2 fallbackSize, AudioClip? block, AudioClip? breakThrough, bool spentIsIdle)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(x, Ground, 0f);

            var sprites = SpritesOf(spriteName);
            SpriteRenderer renderer;
            Sprite? idle = null, blocking = null;
            if (sprites.Length >= 2)
            {
                var visual = new GameObject("Visual");
                visual.transform.SetParent(go.transform, false);
                renderer = visual.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = -1;
                idle = sprites[0];
                blocking = sprites[1];
                renderer.sprite = idle;
            }
            else
            {
                RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, new Vector2(0f, fallbackSize.y / 2f), fallbackSize, WoodColor, 1f);
                renderer = go.GetComponentInChildren<SpriteRenderer>();
            }

            if (mechanism == null)
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(1f, 1.4f);
                box.offset = new Vector2(0f, 0.7f);
            }

            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            var obstacle = go.AddComponent<ChaseObstacle>();
            obstacle.Configure(verbKey, delay, mechanism, renderer, idle, blocking, spentIsIdle ? idle : null);
            obstacle.ConfigureSounds(audio, block, breakThrough);
            return obstacle;
        }

        /// <summary>The tool part of the gate: a mechanism on its own object, so the interactor finds it.</summary>
        private static Mechanism GateMechanism(Transform room, float x, ItemDefinition screwdriver, GameEventString thought)
        {
            var go = new GameObject("Mechanism_JamGate");
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(x - 0.6f, 1.3f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.6f, 1.2f);
            var mechanism = go.AddComponent<Mechanism>();
            // Director: one or two quick steps (spec item 4).
            mechanism.Configure(screwdriver, new[] { new DisassembleStep(DisassembleInput.Right), new DisassembleStep(DisassembleInput.Confirm) }, GateFlag, thought);
            var so = new SerializedObject(mechanism);
            so.FindProperty("_verbKey").stringValue = "interact.chase.gate";
            so.FindProperty("_priority").intValue = 5;
            so.ApplyModifiedPropertiesWithoutUndo();
            return mechanism;
        }

        private static Chaser CreateChaser(Transform room)
        {
            var go = new GameObject("Chaser") { layer = LayerMask.NameToLayer("Enemy") };
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(3f, Ground + 0.04f, 0f); // same pivot as Tomás
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePrefabPath), go.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;

            var steps = go.AddComponent<AudioSource>();
            steps.playOnAwake = false;
            var breath = go.AddComponent<AudioSource>();
            breath.playOnAwake = false;
            breath.loop = true;
            breath.volume = 0.6f;
            breath.clip = Clip("SFX_Chaser_Breath_Loop");

            var stepClips = Enumerable.Range(1, 4).Select(i => Clip($"SFX_Chaser_Step_{i:00}")).Where(c => c != null).Select(c => c!).ToArray();
            var chaser = go.AddComponent<Chaser>();
            chaser.Configure(visual.transform, visual.GetComponentInChildren<Animator>(), steps, stepClips, breath);
            go.SetActive(false);
            return chaser;
        }
    }
}
