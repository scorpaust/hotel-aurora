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
    /// ChasePlayground sub-tree of the sandbox: three rooms one after the other along x (corridor,
    /// lift lobby, service passage; 24 u each from x=308), joined by doors, reached by a door in
    /// RoomA. Layout from the director: screwdriver, start line, a door to shut (room 1), a lift gate
    /// to jam with the screwdriver (room 2), a luggage trolley to knock over and the lit way out
    /// (room 3). Rebuilds only its own sub-tree.
    /// </summary>
    public static class ChaseSetup
    {
        private const string RootName = "ChasePlayground";
        private const string ChaseId = "teste";
        private const float OriginX = 308f;
        private const float RoomWidth = 24f;
        private const float RoomStep = 26f; // 24 u rooms with a 2 u gap, one after the other along x
        private const float DoorInX = 20f; // RoomA local x: free between the ghost passage and the stealth door
        private const float MinVisibleHalfWidth = 5.7f; // same framing as the stealth room; the chaser starts 4.5 behind, on screen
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
            var room1 = Room(root, "ChaseRoom", "Chase 1 · Corridor (F3-02)", 0, CorridorColor);
            var room2 = Room(root, "ChaseRoom2", "Chase 2 · Lift lobby (F3-02)", 1, LobbyColor);
            var room3 = Room(root, "ChaseRoom3", "Chase 3 · Service passage (F3-02)", 2, ServiceColor);

            var doorIn = RoomPlaygroundBuilder.CreateConnectionZoneAt(root, "Door_ToChaseRoom",
                new Vector2(RoomPlaygroundBuilder.PlaygroundOriginX + DoorInX, 1.3f));
            doorIn.Configure(RoomConnectionType.Door, new RoomDestination("ChaseRoom", "Spawn_ChaseRoom"));
            var doorBack = RoomPlaygroundBuilder.CreateConnectionZoneAt(room1, "Door_Back", new Vector2(0.5f, 1.3f));
            doorBack.Configure(RoomConnectionType.Door, new RoomDestination("RoomA", "Spawn_A"));
            // Forward doors only: back doors would lead the chase the wrong way. In the chase they are
            // gone through just by running into them (outside it, E as usual).
            var toLobby = RoomPlaygroundBuilder.CreateConnectionZoneAt(room1, "Door_ToLobby", new Vector2(RoomWidth - 0.5f, 1.3f));
            toLobby.Configure(RoomConnectionType.Door, new RoomDestination("ChaseRoom2", "Spawn_ChaseRoom2"));
            toLobby.ConfigureWalkThroughInChase(true);
            var toService = RoomPlaygroundBuilder.CreateConnectionZoneAt(room2, "Door_ToService", new Vector2(RoomWidth - 0.5f, 1.3f));
            toService.Configure(RoomConnectionType.Door, new RoomDestination("ChaseRoom3", "Spawn_ChaseRoom3"));
            toService.ConfigureWalkThroughInChase(true);
            RoomPlaygroundBuilder.CreateConnectionZoneAt(room3, "Door_Out", new Vector2(RoomWidth - 0.5f, 1.3f))
                .Configure(RoomConnectionType.Door, new RoomDestination("RoomA", "Spawn_A"));
            // Each forward door is lit: the way on reads without HUD.
            Lamp(room1, "Lamp_DoorToLobby", RoomWidth - 0.5f, 2.2f, 0.8f);
            Lamp(room2, "Lamp_DoorToService", RoomWidth - 0.5f, 2.2f, 0.8f);

            var screwdriver = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ScrewdriverPath);
            PickUp(room1, 3f, screwdriver);

            var startLine = Marker(room1, "Line_Start", 6f);
            var restartPoint = Marker(room1, "Point_Restart", 7f);
            restartPoint.localPosition = new Vector3(7f, 0.78f, 0f);
            var finishLine = Marker(room3, "Line_Finish", 20f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_ExitGlow", room3, new Vector2(22f, Ground + 1.1f), new Vector2(1.6f, 2.2f), LightColor, 0.35f);
            Lamp(room3, "Lamp_Exit", 22f, 2.2f, 1.1f);

            var thought = AssetDatabase.LoadAssetAtPath<GameEventString>(ThoughtEventPath);
            var door = Obstacle(room1, "Obstacle_Door", 16f, "interact.chase.door", 3f, null, "SPR_ChaseDoor",
                new Vector2(0.6f, 1.1f), Clip("SFX_Door_Slam"), Clip("SFX_Door_Bang"), spentIsIdle: true);
            door.ConfigureHint("beatriz.chase.02");
            var gateMechanism = GateMechanism(room2, 12f, screwdriver, thought);
            var gate = Obstacle(room2, "Obstacle_LiftGate", 12f, "interact.chase.gate", 4f, gateMechanism, "SPR_ChaseLiftGate",
                new Vector2(0.7f, 1.2f), Clip("SFX_Gate_Jam"), Clip("SFX_Door_Bang"), spentIsIdle: true);
            var trolley = Obstacle(room3, "Obstacle_Trolley", 8f, "interact.chase.trolley", 2f, null, "SPR_ChaseLuggageTrolley",
                new Vector2(0.8f, 0.7f), Clip("SFX_Trolley_Fall"), Clip("SFX_Trolley_Fall"), spentIsIdle: false);
            // Each obstacle is lit, so the eye goes to it before Beatriz says a word.
            Lamp(room1, "Lamp_Door", 16f, 2.0f, 0.6f);
            Lamp(room2, "Lamp_Gate", 12f, 2.0f, 0.6f);
            Lamp(room3, "Lamp_Trolley", 8f, 2.0f, 0.6f);

            var chaser = CreateChaser(room1);
            var sequenceGo = new GameObject("ChaseSequence");
            sequenceGo.transform.SetParent(root, false);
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

        private static Transform Room(Transform root, string id, string displayName, int index, Color color)
        {
            var definition = RoomPlaygroundBuilder.CreateRoomDefinition(id, displayName);
            RoomPlaygroundBuilder.CreateRoom(definition, new Vector2(OriginX + index * RoomStep, 0f), $"Spawn_{id}", color, out var roomObject, RoomWidth);
            roomObject.transform.SetParent(root);
            roomObject.GetComponent<Room>().SetMinVisibleHalfWidth(MinVisibleHalfWidth);
            roomObject.GetComponentsInChildren<RoomSpawnPoint>().First().transform.localPosition = new Vector3(1.5f, 0.78f, 0f);
            return roomObject.transform;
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
