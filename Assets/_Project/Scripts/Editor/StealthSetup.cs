#nullable enable

using System.Linq;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F3-01 Stealth": the test enemy's data, the alert event, footsteps on Tomás and
    /// the StealthPlayground sub-tree of the sandbox (a room at x=260, reached by a door in RoomA).
    /// Rebuilds only its own sub-tree. Layout from the director: spawn, dark corridor, patrol 7–21,
    /// wardrobe at 9, creaking floor 11–14, light 15–18, a known bed at 19.5, a vase on a shelf and
    /// broken glass at the end.
    /// </summary>
    public static class StealthSetup
    {
        private const string RootName = "StealthPlayground";
        private const string RoomId = "StealthRoom";
        private const string SpawnId = "Spawn_Stealth";
        private const float OriginX = 260f;
        private const float MinVisibleHalfWidth = 5.7f; // sight 5 + 0.5 + margin: never seen from off screen, on any screen shape
        // Where feet touch the floor: Tomás stands at the spawn height (0.78) with his feet 0.04 below it.
        private const float Ground = 0.74f; // half width 5.7 > sight 5 + 0.5: never seen from off screen
        private const string Sfx = "Assets/_Project/Audio/SFX/";
        private const string Sprites = "Assets/_Project/Art/Sprites/";
        private const string EnemyPath = "Assets/_Project/Data/Enemies/SO_Enemy_Zombie.asset";
        private const string AlertEventPath = "Assets/_Project/Data/Events/SO_EnemyAlerted.asset";
        private const string ZombiePrefabPath = "Assets/_Project/Prefabs/Characters/PFB_ZombiePreview.prefab";
        private const string TomasPrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";

        private static readonly Color RoomColor = new(0.30f, 0.28f, 0.32f);
        private static readonly Color LightColor = new(1f, 0.89f, 0.64f); // --aurora-light
        private static readonly Color WoodColor = new(0.48f, 0.36f, 0.17f); // --aurora-brass-dim
        private static readonly Color GlassColor = new(0.62f, 0.77f, 0.78f); // --aurora-ghost
        private static readonly Color MarkColor = new(0.11f, 0.09f, 0.08f); // --aurora-ink

        [MenuItem("Aurora/Setup/F3-01 Stealth")]
        public static void Run()
        {
            var enemy = DialogueSetup.GetOrCreate<EnemyDefinition>(EnemyPath);
            enemy.ConfigureStealth("zombie_test", 1.4f, 1.8f);
            EditorUtility.SetDirty(enemy);
            var alerted = DialogueSetup.GetOrCreate<GameEvent>(AlertEventPath);
            SetUpTomas();
            AssetDatabase.SaveAssets();

            if (!RoomPlaygroundBuilder.TryPrepareSandboxScene())
                return;
            BuildPlayground(enemy, alerted);
            Debug.Log("[StealthSetup] F3-01 stealth set up.");
        }

        private static AudioClip? Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sfx}{name}.wav");

        private static AudioClip[] Clips(string prefix) =>
            Enumerable.Range(1, 6).Select(i => Clip($"{prefix}_{i:00}")).Where(c => c != null).Select(c => c!).ToArray();

        private static void SetUpTomas()
        {
            var root = PrefabUtility.LoadPrefabContents(TomasPrefabPath);
            try
            {
                if (!root.TryGetComponent<AudioSource>(out var audio))
                    audio = root.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0f;
                if (!root.TryGetComponent<PlayerStealth>(out var stealth))
                    stealth = root.AddComponent<PlayerStealth>();
                stealth.Configure(audio, Clips("SFX_Footstep_WoodOld"), Clips("SFX_Footstep_Run"));
                PrefabUtility.SaveAsPrefabAsset(root, TomasPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildPlayground(EnemyDefinition definition, GameEvent alerted)
        {
            var existing = GameObject.Find(RootName);
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject(RootName).transform;
            var roomDefinition = RoomPlaygroundBuilder.CreateRoomDefinition(RoomId, "Stealth Room (F3-01)");
            RoomPlaygroundBuilder.CreateRoom(roomDefinition, new Vector2(OriginX, 0f), SpawnId, RoomColor, out var room);
            room.transform.SetParent(root);
            room.GetComponent<Room>().SetMinVisibleHalfWidth(MinVisibleHalfWidth);
            var spawn = room.GetComponentsInChildren<RoomSpawnPoint>().First();
            spawn.transform.localPosition = new Vector3(1.5f, 0.78f, 0f);

            var doorIn = RoomPlaygroundBuilder.CreateConnectionZoneAt(root, "Door_ToStealthRoom",
                new Vector2(RoomPlaygroundBuilder.PlaygroundOriginX + 21.5f, 1.3f));
            doorIn.Configure(RoomConnectionType.Door, new RoomDestination(RoomId, SpawnId));
            var doorBack = RoomPlaygroundBuilder.CreateConnectionZoneAt(room.transform, "Door_Back", new Vector2(0.5f, 1.3f));
            doorBack.Configure(RoomConnectionType.Door, new RoomDestination("RoomA", "Spawn_A"));

            CreateZone<FloorSurface>(room.transform, "Floor_CreakingWood", 11f, 14f, 0.6f, WoodColor, 0.55f)
                .Configure(1.5f, false, Clips("SFX_Footstep_WoodOld"), 1f);
            CreateZone<FloorSurface>(room.transform, "Floor_BrokenGlass", 22f, 23.6f, 0.6f, GlassColor, 0.55f)
                .Configure(2f, true, Clips("SFX_Footstep_Glass"), 1f);
            CreateZone<LitZone>(room.transform, "Light_Lamp", 15f, 18f, 4f, LightColor, 0.18f);

            var trigger = LayerMask.NameToLayer("Trigger");
            CreateSpot(room.transform, "Hide_Wardrobe", 9f, trigger, new string[0], "SPR_HidingWardrobe",
                new Vector2(0.36f, 0.6f), Clip("SFX_Hide_WardrobeOpen"), Clip("SFX_Hide_WardrobeClose"));
            var bed = CreateSpot(room.transform, "Hide_Bed", 19.5f, trigger, new[] { "zombie_test" }, "SPR_HidingBed",
                new Vector2(0.56f, 0.32f), Clip("SFX_Hide_BedSlide"), Clip("SFX_Hide_BedSlide"));
            // A known spot must show it in the world: claw marks on the floor beside the bed.
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_ClawMarks", bed.transform, new Vector2(-0.5f, 0.02f), new Vector2(0.4f, 0.04f), MarkColor, 1f);

            CreateVase(room.transform, 22.8f);
            CreateEnemy(room.transform, definition, alerted);

            var sandbox = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sandbox);
            EditorSceneManager.SaveScene(sandbox);
        }

        private static T CreateZone<T>(Transform room, string name, float fromX, float toX, float height, Color color, float alpha) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(room, false);
            // Floors reach up past his feet, or his collider never touches them.
            var size = new Vector2(toX - fromX, height);
            go.transform.localPosition = new Vector3((fromX + toX) / 2f, Ground + size.y / 2f - 0.15f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, Vector2.zero, size, color, alpha);
            return go.AddComponent<T>();
        }

        private static HidingSpot CreateSpot(Transform room, string name, float x, int layer, string[] knownBy, string spriteName,
            Vector2 fallbackSize, AudioClip? enter, AudioClip? exit)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(x, Ground, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 1.2f);
            box.offset = new Vector2(0f, 0.6f);

            var sprites = AssetDatabase.LoadAllAssetsAtPath($"{Sprites}{spriteName}.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
            SpriteRenderer renderer;
            if (sprites.Length > 0)
            {
                var visual = new GameObject("Visual");
                visual.transform.SetParent(go.transform, false);
                renderer = visual.AddComponent<SpriteRenderer>();
                renderer.sprite = sprites[0];
                renderer.sortingOrder = -2;
            }
            else
            {
                RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, new Vector2(0f, fallbackSize.y / 2f), fallbackSize, WoodColor, 1f);
                renderer = go.GetComponentInChildren<SpriteRenderer>();
            }

            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            var spot = go.AddComponent<HidingSpot>();
            spot.Configure(knownBy, renderer, sprites.Length > 0 ? sprites[0] : null, sprites.Length > 1 ? sprites[1] : null);
            spot.ConfigureSounds(audio, enter, exit, Clip("SFX_Breath_Hold"), Clip("SFX_Breath_ReleaseSafe"), Clip("SFX_Breath_Gasp"));
            return spot;
        }

        private static void CreateVase(Transform room, float x)
        {
            var go = new GameObject("Knock_Vase");
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(x, Ground + 0.4f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.6f, 1.4f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Shelf", go.transform, new Vector2(0f, -0.1f), new Vector2(0.6f, 0.06f), WoodColor, 1f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, new Vector2(0f, 0.08f), new Vector2(0.12f, 0.24f), GlassColor, 1f);
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            go.AddComponent<FallingObject>().Configure(go.transform.Find("Visual"), audio, Clip("SFX_Object_FallLoud"));
        }

        private static void CreateEnemy(Transform room, EnemyDefinition definition, GameEvent alerted)
        {
            var points = new[] { 7f, 21f }.Select(px =>
            {
                var point = new GameObject($"Patrol_{px:0}").transform;
                point.SetParent(room, false);
                point.localPosition = new Vector3(px, Ground, 0f);
                return point;
            }).ToArray();

            var go = new GameObject("Enemy_Zombie") { layer = LayerMask.NameToLayer("Enemy") };
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(14f, Ground + 0.04f, 0f); // same pivot as Tomás
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePrefabPath), go.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            var enemy = go.AddComponent<StealthEnemy>();
            enemy.Configure(definition, points, LayerMask.GetMask("Environment"), LayerMask.GetMask("Trigger"), visual.transform, visual.GetComponentInChildren<Animator>());
            enemy.ConfigureSounds(audio, Clip("SFX_Enemy_Suspicious"), Clip("SFX_Enemy_Alert"), alerted);
        }
    }
}
