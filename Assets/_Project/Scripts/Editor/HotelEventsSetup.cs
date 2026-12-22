#nullable enable

using System.Collections.Generic;
using System.Linq;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F3-03 Hotel Events": the event definitions, the father's notes in the guest
    /// book and the HotelPlayground sub-tree of the sandbox — nine rooms one after the other from
    /// x=420 (step 26), each with one event to test alone, joined by doors, entered from RoomA, with
    /// a HotelDirector over them (they are also the test wing for the 10-minute run). Rebuilds only
    /// its own sub-tree. Layout from the director of fear (F3-03 Registo).
    /// </summary>
    public static class HotelEventsSetup
    {
        private const string RootName = "HotelPlayground";
        private const float OriginX = 420f;
        private const float RoomStep = 26f;
        private const float RoomWidth = 24f;
        private const float Ground = 0.74f;
        private const float MinVisibleHalfWidth = 5.7f;
        private const float DoorInX = 7f; // RoomA local x: between the memory fragment and Beatriz's talk spot
        private const string Sfx = "Assets/_Project/Audio/SFX/";
        private const string Sprites = "Assets/_Project/Art/Sprites/";
        private const string Events = "Assets/_Project/Data/Events/";
        private const string DefinitionsFolder = "Assets/_Project/Data/HotelEvents/";
        private const string CatalogPath = "Assets/_Project/Data/SO_GuestBookCatalog.asset";
        private const string MemoriesFolder = "Assets/_Project/Data/Memories/";
        private const string TapePath = "Assets/_Project/Data/Items/SO_Item_ElectricalTape.asset";

        private const string CorridorFlag = "hotel.corredor.teste.mudou";
        private const string CollapseKeyFlag = "quarto.teste.chave";
        private const string CollapseDoneFlag = "quarto.teste.desfeito";
        private const string RecognisedFlag = "pai.aviso.teste.reconhecido";
        private const string NoteLightsFlag = "livro.pai_luzes.encontrada";
        private const string VentFlag = "pai.aviso.teste.conduta";
        private const string TapeFlag = "pai.aviso.teste.fita";

        private static readonly string[] RoomIds =
            { "HE_Stair", "HE_Lift", "HE_Mirror", "HE_CorridorA", "HE_CorridorB", "HE_CorridorC", "HE_Collapse", "HE_Voices", "HE_Electrical" };

        private static readonly Color RoomColor = new(0.29f, 0.27f, 0.30f);
        private static readonly Color AltRoomColor = new(0.33f, 0.27f, 0.27f);
        private static readonly Color DarkRoomColor = new(0.18f, 0.17f, 0.19f);
        private static readonly Color WoodColor = new(0.48f, 0.36f, 0.17f); // --aurora-brass-dim
        private static readonly Color BrassColor = new(0.72f, 0.54f, 0.24f); // --aurora-brass
        private static readonly Color LightColor = new(1f, 0.89f, 0.64f); // --aurora-light
        private static readonly Color GhostColor = new(0.62f, 0.77f, 0.78f); // --aurora-ghost
        private static readonly Color InkColor = new(0.11f, 0.09f, 0.08f); // --aurora-ink
        private static readonly Color SepiaColor = new(0.55f, 0.42f, 0.28f);

        [MenuItem("Aurora/Setup/F3-03 Hotel Events")]
        public static void Run()
        {
            var definitions = CreateDefinitions();
            var notes = CreateFatherNotes();
            foreach (var flag in new[]
                     {
                         CorridorFlag, CollapseKeyFlag, CollapseDoneFlag, RecognisedFlag, NoteLightsFlag, VentFlag, TapeFlag,
                         "elevador.teste.assustado", "hotel.aviso.escada", "hotel.aviso.elevador", "hotel.aviso.quarto",
                         "beatriz.luzes.vistas", "beatriz.corredor.visto", "perseguicao.quarto_teste.concluida"
                     })
                DialogueSetup.RegisterFlag(flag, "F3-03 living hotel (sandbox).");
            AssetDatabase.SaveAssets();

            if (!RoomPlaygroundBuilder.TryPrepareSandboxScene())
                return;
            BuildPlayground(definitions, notes.lights);
            FlagKeysGenerator.Generate();
            Debug.Log("[HotelEventsSetup] F3-03 hotel events set up.");
        }

        private static Dictionary<HotelEventKind, HotelEventDefinition> CreateDefinitions()
        {
            if (!AssetDatabase.IsValidFolder(DefinitionsFolder.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "HotelEvents");
            var result = new Dictionary<HotelEventKind, HotelEventDefinition>();
            foreach (HotelEventKind kind in System.Enum.GetValues(typeof(HotelEventKind)))
            {
                var definition = DialogueSetup.GetOrCreate<HotelEventDefinition>($"{DefinitionsFolder}SO_HotelEvent_{kind}.asset");
                definition.Configure(kind.ToString().ToLowerInvariant(), kind, HotelEventTuning.DefaultFor(kind), kind == HotelEventKind.CollapsingRoom);
                EditorUtility.SetDirty(definition);
                result[kind] = definition;
            }

            return result;
        }

        /// <summary>Two notes: one teaches the lights (picked up), one unlocks when the warning is recognised.</summary>
        private static (GuestBookEntry lights, GuestBookEntry sparks) CreateFatherNotes()
        {
            var lights = DialogueSetup.GetOrCreate<GuestBookEntry>($"{MemoriesFolder}SO_GuestBookEntry_FatherLights.asset");
            lights.Configure("pai_luzes", GuestBookEntryKind.FatherNote, "livro.pai_luzes.titulo", "livro.pai_luzes.texto", null, NoteLightsFlag, false);
            var sparks = DialogueSetup.GetOrCreate<GuestBookEntry>($"{MemoriesFolder}SO_GuestBookEntry_FatherSparks.asset");
            sparks.Configure("pai_faiscas", GuestBookEntryKind.FatherNote, "livro.pai_faiscas.titulo", "livro.pai_faiscas.texto", null, RecognisedFlag, false);
            EditorUtility.SetDirty(lights);
            EditorUtility.SetDirty(sparks);

            var catalog = AssetDatabase.LoadAssetAtPath<GuestBookCatalog>(CatalogPath);
            if (catalog != null)
            {
                var so = new SerializedObject(catalog);
                var entries = so.FindProperty("_entries");
                foreach (var entry in new[] { lights, sparks })
                {
                    var present = false;
                    for (var i = 0; i < entries.arraySize; i++)
                        present |= entries.GetArrayElementAtIndex(i).objectReferenceValue == entry;
                    if (present)
                        continue;
                    entries.arraySize++;
                    entries.GetArrayElementAtIndex(entries.arraySize - 1).objectReferenceValue = entry;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return (lights, sparks);
        }

        private static AudioClip? Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sfx}{name}.wav");

        private static AudioClip[] Clips(params string[] names) =>
            names.Select(Clip).Where(c => c != null).Select(c => c!).ToArray();

        private static Sprite[] SpritesOf(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Sprites}{name}.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();

        private static void BuildPlayground(Dictionary<HotelEventKind, HotelEventDefinition> definitions, GuestBookEntry lightsNote)
        {
            var existing = GameObject.Find(RootName);
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject(RootName).transform;
            var rooms = new Dictionary<string, Transform>();
            for (var i = 0; i < RoomIds.Length; i++)
            {
                var color = RoomIds[i] switch { "HE_CorridorC" => AltRoomColor, "HE_Electrical" => DarkRoomColor, _ => RoomColor };
                rooms[RoomIds[i]] = Room(root, RoomIds[i], i, color);
            }

            Doors(root, rooms);
            var caught = AssetDatabase.LoadAssetAtPath<GameEventString>($"{Events}SO_ChaseCaught.asset");
            var restarted = AssetDatabase.LoadAssetAtPath<GameEvent>($"{Events}SO_ChaseRestarted.asset");

            Stair(rooms["HE_Stair"], definitions[HotelEventKind.FoldingStair]);
            Lift(rooms["HE_Lift"], definitions[HotelEventKind.FearfulLift], caught, restarted);
            Mirror(rooms["HE_Mirror"], "Mirror_Ambient", 6f, definitions[HotelEventKind.Mirror], solution: false);
            Mirror(rooms["HE_Mirror"], "Mirror_Solution", 14f, definitions[HotelEventKind.Mirror], solution: true);
            Corridor(rooms["HE_CorridorA"], rooms["HE_CorridorC"], definitions[HotelEventKind.ChangingCorridor]);
            Collapse(rooms["HE_Collapse"], definitions[HotelEventKind.CollapsingRoom], caught, restarted);
            Voices(rooms["HE_Voices"], definitions[HotelEventKind.Bell], definitions[HotelEventKind.Voices]);
            Electrical(rooms["HE_Electrical"], lightsNote);

            var directorGo = new GameObject("HotelDirector");
            directorGo.transform.SetParent(root, false);
            // Sandbox: tension builds 6x faster and the dev overlay shows it, so events come while testing.
            directorGo.AddComponent<HotelDirector>().Configure(new[] { "HE_Electrical" }, tensionRiseScale: 6f, showOverlay: true);

            var sandbox = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sandbox);
            EditorSceneManager.SaveScene(sandbox);
        }

        private static Transform Room(Transform root, string id, int index, Color color)
        {
            var definition = RoomPlaygroundBuilder.CreateRoomDefinition(id, $"{id} (F3-03)");
            RoomPlaygroundBuilder.CreateRoom(definition, new Vector2(OriginX + index * RoomStep, 0f), $"Spawn_{id}", color, out var roomObject, RoomWidth);
            roomObject.transform.SetParent(root);
            roomObject.GetComponent<Room>().SetMinVisibleHalfWidth(MinVisibleHalfWidth);
            roomObject.GetComponentsInChildren<RoomSpawnPoint>().First().transform.localPosition = new Vector3(1.5f, 0.78f, 0f);
            return roomObject.transform;
        }

        private static RoomDestination To(string id) => id == "RoomA" ? new RoomDestination("RoomA", "Spawn_A") : new RoomDestination(id, $"Spawn_{id}");

        private static RoomConnection Door(Transform parent, string name, float localX, RoomDestination destination)
        {
            var door = RoomPlaygroundBuilder.CreateConnectionZoneAt(parent, name, new Vector2(localX, 1.3f));
            door.Configure(RoomConnectionType.Door, destination);
            return door;
        }

        private static void Doors(Transform root, Dictionary<string, Transform> rooms)
        {
            Door(root, "Door_ToHotelPlayground", RoomPlaygroundBuilder.PlaygroundOriginX + DoorInX, To("HE_Stair"));

            Door(rooms["HE_Stair"], "Door_Back", 0.5f, To("RoomA"));
            Door(rooms["HE_Stair"], "Door_Next", RoomWidth - 0.5f, To("HE_Lift"));
            Door(rooms["HE_Lift"], "Door_Back", 0.5f, To("HE_Stair"));
            Door(rooms["HE_Lift"], "Door_Next", RoomWidth - 0.5f, To("HE_Mirror"));
            Door(rooms["HE_Mirror"], "Door_Back", 0.5f, To("HE_Lift"));
            Door(rooms["HE_Mirror"], "Door_Next", RoomWidth - 0.5f, To("HE_CorridorA"));
            Door(rooms["HE_CorridorA"], "Door_Back", 0.5f, To("HE_Mirror"));

            // The changing door: B as usual, C once the corridor has changed (flag 1).
            RoomPlaygroundBuilder.CreateConnectionZoneAt(rooms["HE_CorridorA"], "Door_Changing", new Vector2(RoomWidth - 0.5f, 1.3f))
                .Configure(RoomConnectionType.Door, To("HE_CorridorB"), CorridorFlag, 0, To("HE_CorridorC"));
            Door(rooms["HE_CorridorB"], "Door_Back", 0.5f, To("HE_CorridorA"));
            Door(rooms["HE_CorridorC"], "Door_Back", 0.5f, To("HE_CorridorA"));

            // Once the room has come apart, its door leads past it.
            foreach (var corridor in new[] { "HE_CorridorB", "HE_CorridorC" })
                RoomPlaygroundBuilder.CreateConnectionZoneAt(rooms[corridor], "Door_Next", new Vector2(RoomWidth - 0.5f, 1.3f))
                    .Configure(RoomConnectionType.Door, To("HE_Collapse"), CollapseDoneFlag, 0, To("HE_Voices"));

            Door(rooms["HE_Collapse"], "Door_Back", 0.5f, To("HE_CorridorB"));
            Door(rooms["HE_Collapse"], "Door_Next", RoomWidth - 0.5f, To("HE_Voices")).ConfigureWalkThroughInChase(true);
            Door(rooms["HE_Voices"], "Door_Back", 0.5f, To("HE_CorridorB"));
            Door(rooms["HE_Voices"], "Door_Next", RoomWidth - 0.5f, To("HE_Electrical"));
            Door(rooms["HE_Electrical"], "Door_Back", 0.5f, To("HE_Voices"));
            Door(rooms["HE_Electrical"], "Door_Next", RoomWidth - 0.5f, To("RoomA"));
        }

        private static T Event<T>(GameObject go, HotelEventDefinition definition) where T : HotelEvent
        {
            var hotelEvent = go.AddComponent<T>();
            hotelEvent.SetDefinition(definition);
            return hotelEvent;
        }

        private static AudioSource Audio(GameObject go, float volume = 1f)
        {
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.volume = volume;
            return audio;
        }

        private static ParticleSystem Particles(Transform parent, string name, Vector2 local, Vector2 area, Color color, float rate)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.5f;
            main.startLifetime = 1.2f;
            main.startSpeed = 0.2f;
            main.startSize = 0.03f;
            main.gravityModifier = 0.15f;
            main.startColor = color;
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.x, area.y, 0.1f);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            return particles;
        }

        private static ParticleSystem Dust(Transform parent, Vector2 local, Vector2 area) =>
            Particles(parent, "Dust", local, area, new Color(0.7f, 0.66f, 0.6f, 0.7f), 40f);

        private static Light2D Lamp(Transform parent, string name, Vector2 local, Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = radius;
            return light;
        }

        private static SpriteRenderer SpriteChild(Transform parent, string name, Sprite sprite, Vector2 local, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localPosition = local;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static GameObject Zone(Transform parent, string name, Vector2 local, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            return go;
        }

        // --- Rooms ---

        private static void Stair(Transform room, HotelEventDefinition definition)
        {
            // At the sprites' own scale (Tomás is ~0.48 u tall): 12 steps of 16x8 px rising 1.2 u over
            // 1.9 u, from x=3, then a landing to the far door.
            const int stepCount = 12;
            const float run = 0.16f, rise = 0.1f;
            var go = Zone(room, "FoldingStair", new Vector2(3f + stepCount * run / 2f, Ground + stepCount * rise / 2f + 0.2f),
                new Vector2(stepCount * run + 0.4f, stepCount * rise + 0.8f));
            var stair = go.AddComponent<StairZone>();
            var so = new SerializedObject(stair);
            var centre = (Vector2)go.transform.localPosition;
            so.FindProperty("_bottomLocalOffset").vector2Value = new Vector2(3f, 0.78f) - centre;
            so.FindProperty("_topLocalOffset").vector2Value = new Vector2(3f + stepCount * run, 0.78f + stepCount * rise) - centre;
            so.ApplyModifiedPropertiesWithoutUndo();

            var pieces = SpritesOf("SPR_FoldingStairPieces");
            var steps = new List<Transform>();
            for (var i = 0; i < stepCount; i++)
            {
                var pivot = new GameObject($"Step_{i}").transform;
                pivot.SetParent(room, false);
                pivot.localPosition = new Vector3(3f + i * run, Ground + i * rise, 0f);
                if (pieces.Length > 0)
                    SpriteChild(pivot, "Visual", pieces[i == 6 && pieces.Length > 1 ? 1 : 0], new Vector2(run / 2f, 0f), -2);
                else
                    RoomPlaygroundBuilder.CreateColoredQuad("Visual", pivot, new Vector2(run / 2f, 0.04f), new Vector2(run, 0.08f), WoodColor, 1f);
                steps.Add(pivot);
            }

            var top = 3f + stepCount * run;
            // The landing runs to the far door, so walking on at the top never looks like walking on air.
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Landing", room, new Vector2((top + RoomWidth) / 2f, Ground + stepCount * rise - 0.02f),
                new Vector2(RoomWidth - top, 0.08f), WoodColor, 1f);
            if (pieces.Length > 2)
                for (var i = 0; i < 4; i++)
                    SpriteChild(room, $"Visual_Rail_{i}", pieces[2], new Vector2(3.2f + i * 0.48f, Ground + 0.32f + i * 0.3f), -3);
            var dust = Dust(go.transform, Vector2.zero, new Vector2(stepCount * run, stepCount * rise));
            Event<FoldingStairEvent>(go, definition).Configure(stair, steps.ToArray(), dust, Audio(go), Clip("SFX_Stair_Fold"), Clip("SFX_Stair_Slide"));
        }

        private static void Lift(Transform room, HotelEventDefinition definition, GameEventString? caught, GameEvent? restarted)
        {
            var restart = new GameObject("Point_Restart").transform;
            restart.SetParent(room, false);
            restart.localPosition = new Vector3(3f, 0.78f, 0f);

            var go = new GameObject("FearfulLift");
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(10f, Ground, 0f);
            // At the sprites' own scale: the cabin art is 48x64 px (0.48 x 0.64 u); Tomás ~0.48 u tall.
            var cabin = go.AddComponent<BoxCollider2D>();
            cabin.isTrigger = true;
            cabin.size = new Vector2(0.44f, 0.64f);
            cabin.offset = new Vector2(0f, 0.32f);

            var cabinVisual = new GameObject("Visual_Cabin").transform;
            cabinVisual.SetParent(go.transform, false);
            var lift = SpritesOf("SPR_FearfulLift");
            if (lift.Length > 0)
                SpriteChild(cabinVisual, "Sprite", lift[0], Vector2.zero, -3);
            else
                RoomPlaygroundBuilder.CreateColoredQuad("Quad", cabinVisual, new Vector2(0f, 0.32f), new Vector2(0.48f, 0.64f), BrassColor, 0.5f);
            if (lift.Length > 1)
                SpriteChild(go.transform, "Visual_Dial", lift[1], new Vector2(0f, 0.68f), -2);

            var dial = new GameObject("Dial_Pointer").transform;
            dial.SetParent(go.transform, false);
            dial.localPosition = new Vector3(0f, 0.69f, 0f);
            if (lift.Length > 2)
                SpriteChild(dial, "Visual", lift[2], Vector2.zero, -1);
            else
                RoomPlaygroundBuilder.CreateColoredQuad("Visual", dial, new Vector2(0f, 0.05f), new Vector2(0.02f, 0.1f), InkColor, 1f);

            var doors = new GameObject("Doors").transform;
            doors.SetParent(go.transform, false);
            var gate = SpritesOf("SPR_ChaseLiftGate");
            if (gate.Length > 1)
                SpriteChild(doors, "Visual", gate[1], Vector2.zero, 3).transform.localScale = new Vector3(1.4f, 1.1f, 1f);
            else
                RoomPlaygroundBuilder.CreateColoredQuad("Visual", doors, new Vector2(0f, 0.32f), new Vector2(0.48f, 0.64f), InkColor, 0.8f);

            var light = Lamp(go.transform, "Light_Cabin", new Vector2(0f, 0.55f), LightColor, 0.9f, 0.7f);

            var panel = Zone(go.transform, "LiftPanel", new Vector2(0.16f, 0.3f), new Vector2(0.2f, 0.4f));
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", panel.transform, Vector2.zero, new Vector2(0.04f, 0.07f), BrassColor, 1f);

            var tremble = Audio(go, 0.6f);
            tremble.loop = true;
            tremble.clip = Clip("SFX_Lift_Tremble_Loop");
            var hotelEvent = Event<FearfulLiftEvent>(go, definition);
            hotelEvent.Configure("teste", cabin, doors, new Vector2(-0.52f, 0f), Vector2.zero, restart);
            hotelEvent.ConfigureLook(cabinVisual, dial, light);
            hotelEvent.ConfigureCaught(caught, restarted, HotelCaught.DefaultLines());
            hotelEvent.ConfigureSounds(Audio(go), tremble, Clip("SFX_Lift_FloorRefuse"), Clip("SFX_Lift_DoorsWarn"), Clip("SFX_Lift_DoorsCrush"));
            panel.AddComponent<LiftPanel>().Configure(hotelEvent);
        }

        private static void Mirror(Transform room, string name, float x, HotelEventDefinition definition, bool solution)
        {
            var go = Zone(room, name, new Vector2(x, Ground), new Vector2(1.6f, 0.8f));
            var front = go.GetComponent<BoxCollider2D>();
            front.offset = new Vector2(0f, 0.4f);

            var frames = SpritesOf("SPR_HauntedMirror");
            if (frames.Length > 0)
            {
                SpriteChild(go.transform, "Visual_Frame", frames[0], new Vector2(0f, 0.08f), -4);
            }
            else
            {
                RoomPlaygroundBuilder.CreateColoredQuad("Visual_Frame", go.transform, new Vector2(0f, 0.36f), new Vector2(0.32f, 0.56f), BrassColor, 1f);
                RoomPlaygroundBuilder.CreateColoredQuad("Visual_Glass", go.transform, new Vector2(0f, 0.36f), new Vector2(0.24f, 0.44f), InkColor, 1f);
            }

            // The glass: only what is behind it shows the reflection.
            var maskGo = new GameObject("Glass_Mask");
            maskGo.transform.SetParent(go.transform, false);
            maskGo.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            maskGo.transform.localScale = new Vector3(0.22f, 0.42f, 1f);
            maskGo.AddComponent<SpriteMask>().sprite = RoomPlaygroundBuilder.GetOrCreateWhiteSprite();

            var reflection = new GameObject("Reflection").AddComponent<SpriteRenderer>();
            reflection.transform.SetParent(go.transform, false);
            reflection.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            reflection.color = new Color(0.82f, 0.84f, 0.9f, 0.75f);
            reflection.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            reflection.sortingOrder = -3;
            reflection.enabled = false;

            GameObject? past = null;
            if (solution)
            {
                // The past (sepia) behind the glass: the order of three marks.
                past = new GameObject("Past_Solution");
                past.transform.SetParent(go.transform, false);
                RoomPlaygroundBuilder.CreateColoredQuad("Visual_Past", past.transform, new Vector2(0f, 0.36f), new Vector2(0.22f, 0.42f), SepiaColor, 0.95f);
                var heights = new[] { 1, 3, 2 };
                for (var i = 0; i < 3; i++)
                    RoomPlaygroundBuilder.CreateColoredQuad($"Visual_Mark_{i}", past.transform, new Vector2(-0.06f + i * 0.06f, 0.2f + 0.07f * heights[i]),
                        new Vector2(0.03f, 0.03f), InkColor, 1f);
                past.SetActive(false);
            }

            Event<HauntedMirrorEvent>(go, definition).Configure(front, reflection, past, Audio(go, 0.7f), Clip("SFX_Mirror_Desync"));
        }

        private static void Corridor(Transform roomA, Transform roomC, HotelEventDefinition definition)
        {
            var go = roomA.Find("Door_Changing").gameObject;
            Event<ChangingCorridorEvent>(go, definition).Configure(CorridorFlag, "HE_CorridorB", Audio(go, 0.5f), Clip("SFX_Hotel_Settle"));
            // The other side: a different door number (a brass plate) and Beatriz noticing.
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_DoorPlate", roomC, new Vector2(0.5f, 2.3f), new Vector2(0.3f, 0.18f), BrassColor, 1f);
            var notice = Zone(roomC, "Beatriz_NotHere", new Vector2(3f, 1.3f), new Vector2(1f, 1.6f));
            notice.AddComponent<BeatrizTrigger>().Configure("beatriz.event.corridor.01", "beatriz.corredor.visto");
        }

        private static void Collapse(Transform room, HotelEventDefinition definition, GameEventString? caught, GameEvent? restarted)
        {
            // The room's own key: taking it only sets the flag (no inventory, so it can never be refused).
            var key = Zone(room, "RoomKey", new Vector2(4f, Ground + 0.15f), new Vector2(0.5f, 0.5f));
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", key.transform, Vector2.zero, new Vector2(0.08f, 0.04f), BrassColor, 1f);
            var keySwitch = key.AddComponent<Switch>();
            var keySo = new SerializedObject(keySwitch);
            keySo.FindProperty("_verbKey").stringValue = "interact.pickup";
            keySo.FindProperty("_flagKey").stringValue = CollapseKeyFlag;
            keySo.FindProperty("_toggles").boolValue = false;
            keySo.ApplyModifiedPropertiesWithoutUndo();

            var restart = new GameObject("Point_Restart").transform;
            restart.SetParent(room, false);
            restart.localPosition = new Vector3(5f, 0.78f, 0f);
            var finish = new GameObject("Line_Finish").transform;
            finish.SetParent(room, false);
            finish.localPosition = new Vector3(21f, Ground, 0f);

            // The wardrobe ahead, announced: knock it over to hold the collapse back.
            var wardrobe = Zone(room, "Obstacle_Wardrobe", new Vector2(12f, Ground), new Vector2(0.8f, 0.9f));
            wardrobe.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
            var wardrobeSprites = SpritesOf("SPR_HidingWardrobe");
            SpriteRenderer wardrobeRenderer;
            if (wardrobeSprites.Length > 0)
            {
                wardrobeRenderer = SpriteChild(wardrobe.transform, "Visual", wardrobeSprites[0], Vector2.zero, -1);
            }
            else
            {
                RoomPlaygroundBuilder.CreateColoredQuad("Visual", wardrobe.transform, new Vector2(0f, 0.6f), new Vector2(0.7f, 1.2f), WoodColor, 1f);
                wardrobeRenderer = wardrobe.GetComponentInChildren<SpriteRenderer>();
            }

            var obstacle = wardrobe.AddComponent<ChaseObstacle>();
            obstacle.Configure("interact.knock", 2f, null, wardrobeRenderer, wardrobeRenderer.sprite, wardrobeRenderer.sprite, null);
            obstacle.ConfigureSounds(Audio(wardrobe), Clip("SFX_Trolley_Fall"), Clip("SFX_Object_FallLoud"));

            // The collapse front: the chaser, with no body — rubble and dust.
            var front = new GameObject("CollapseFront") { layer = LayerMask.NameToLayer("Enemy") };
            front.transform.SetParent(room, false);
            front.transform.localPosition = new Vector3(0f, Ground + 0.04f, 0f);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(front.transform, false);
            RoomPlaygroundBuilder.CreateColoredQuad("Rubble", visual, new Vector2(-0.5f, 0.5f), new Vector2(1f, 1.2f), InkColor, 0.95f);
            Dust(visual, new Vector2(0f, 1.1f), new Vector2(0.3f, 0.1f));
            var chaser = front.AddComponent<Chaser>();
            chaser.Configure(visual, null, Audio(front, 0.7f), Clips("SFX_Object_FallLoud"), null);
            front.SetActive(false);

            var sequenceGo = new GameObject("CollapseChase");
            sequenceGo.transform.SetParent(room, false);
            var sequence = sequenceGo.AddComponent<ChaseSequence>();
            sequence.Configure("quarto_teste", chaser, new[] { obstacle }, null!, restart, finish, null, System.Array.Empty<string>());
            sequence.ConfigureLines(HotelCaught.DefaultLines(), Enumerable.Range(1, 5).Select(i => $"beatriz.caught.{i:00}").ToArray());
            sequence.ConfigureFeedback(caught, restarted, Audio(sequenceGo), Clip("SFX_Chase_Stinger"), Clip("SFX_Caught"));

            var go = new GameObject("CollapsingRoom");
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(12f, Ground + 1.6f, 0f);
            var dust = Dust(go.transform, Vector2.zero, new Vector2(22f, 0.3f));
            var collapse = Event<CollapsingRoomEvent>(go, definition);
            collapse.Configure(CollapseKeyFlag, CollapseDoneFlag, sequence, dust, Audio(go), Clip("SFX_Room_Collapse"));
            collapse.ConfigureObjective(key);
        }

        private static void Voices(Transform room, HotelEventDefinition bell, HotelEventDefinition voices)
        {
            var desk = new GameObject("Reception_Desk");
            desk.transform.SetParent(room, false);
            desk.transform.localPosition = new Vector3(6f, Ground, 0f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Desk", desk.transform, new Vector2(0f, 0.17f), new Vector2(0.8f, 0.34f), WoodColor, 1f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Bell", desk.transform, new Vector2(0.2f, 0.38f), new Vector2(0.06f, 0.05f), BrassColor, 1f);
            Event<BellVoicesEvent>(desk, bell).Configure(false, Audio(desk, 0.8f), Clips("SFX_Reception_Bell"), desk.transform);

            var whispers = new GameObject("Whispers");
            whispers.transform.SetParent(room, false);
            whispers.transform.localPosition = new Vector3(12f, Ground, 0f);
            Event<BellVoicesEvent>(whispers, voices).Configure(true, Audio(whispers, 0.7f), Clips("SFX_Whisper_Name_01", "SFX_Whisper_Name_02"), null);
        }

        private static void Electrical(Transform room, GuestBookEntry lightsNote)
        {
            // The note that teaches the signature, before the first warning.
            var note = Zone(room, "Note_FatherLights", new Vector2(2.5f, 1f), new Vector2(0.4f, 0.4f));
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", note.transform, Vector2.zero, new Vector2(0.26f, 0.32f), new Color(0.78f, 0.78f, 0.78f), 1f);
            note.AddComponent<GuestBookPickUp>().Configure(lightsNote, AssetDatabase.LoadAssetAtPath<GameEventString>($"{Events}SO_GuestBookOpenRequested.asset"));

            var go = Zone(room, "ElectricalHint", new Vector2(RoomWidth / 2f, 2f), new Vector2(RoomWidth, 4f));
            var area = go.GetComponent<BoxCollider2D>();
            var frames = SpritesOf("SPR_ElectricalHint");
            var lamps = new List<Light2D>();
            var sprites = new List<SpriteRenderer>();
            foreach (var x in new[] { 4f, 8f, 12f, 16f, 20f })
            {
                var light = Lamp(go.transform, $"Lamp_{x:0}", new Vector2(x - RoomWidth / 2f, Ground + 0.75f - 2f), LightColor, 0.9f, 0.9f);
                lamps.Add(light);
                SpriteRenderer sprite;
                if (frames.Length >= 2)
                {
                    sprite = SpriteChild(light.transform, "Visual", frames[0], Vector2.zero, -1);
                }
                else
                {
                    sprite = SpriteChild(light.transform, "Visual", RoomPlaygroundBuilder.GetOrCreateWhiteSprite(), Vector2.zero, -1);
                    sprite.color = BrassColor;
                    sprite.transform.localScale = new Vector3(0.12f, 0.18f, 1f);
                }

                sprites.Add(sprite);
            }

            var last = Zone(room, "Zone_LastLamp", new Vector2(20.5f, 1.3f), new Vector2(2f, 2f));

            // The sparking socket and the vent beside it, with the hidden tool behind.
            var socket = new GameObject("Socket");
            socket.transform.SetParent(room, false);
            socket.transform.localPosition = new Vector3(21f, Ground + 0.12f, 0f);
            if (frames.Length >= 4)
                SpriteChild(socket.transform, "Visual", frames[3], Vector2.zero, -1);
            else
                RoomPlaygroundBuilder.CreateColoredQuad("Visual", socket.transform, Vector2.zero, new Vector2(0.1f, 0.1f), GhostColor, 1f);

            var sparks = Particles(socket.transform, "Sparks", Vector2.zero, new Vector2(0.05f, 0.05f), LightColor, 0f);
            var sparksMain = sparks.main;
            sparksMain.startSpeed = 1.2f;
            sparksMain.startLifetime = 0.25f;
            sparksMain.gravityModifier = 1f;

            var hint = go.AddComponent<ElectricalHint>();
            hint.Configure(lamps.ToArray(), sprites.ToArray(), frames.Length >= 2 ? frames[0] : null, frames.Length >= 2 ? frames[1] : null,
                area, last.GetComponent<BoxCollider2D>(), RecognisedFlag);
            hint.ConfigureSocket(sparks, Audio(go), Clip("SFX_Socket_Spark"), Clip("SFX_Light_Click"));

            var vent = Zone(room, "Vent", new Vector2(21.6f, Ground + 0.2f), new Vector2(0.4f, 0.5f));
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Cover", vent.transform, Vector2.zero, new Vector2(0.2f, 0.16f), InkColor, 1f);
            var cover = vent.transform.Find("Visual_Cover").gameObject;

            var tape = Zone(room, "PickUp_Tape", new Vector2(21.6f, Ground + 0.2f), new Vector2(0.4f, 0.4f));
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", tape.transform, Vector2.zero, new Vector2(0.1f, 0.1f), GhostColor, 1f);
            tape.AddComponent<PickUp>().Configure(AssetDatabase.LoadAssetAtPath<ItemDefinition>(TapePath), TapeFlag);
            tape.SetActive(false);

            var mechanism = vent.AddComponent<Mechanism>();
            mechanism.Configure(null, new[] { new DisassembleStep(DisassembleInput.Confirm) }, VentFlag, null);
            var so = new SerializedObject(mechanism);
            so.FindProperty("_verbKey").stringValue = "interact.vent.open";
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddBoolPersistentListener(mechanism.OnOpened, cover.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(mechanism.OnOpened, tape.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(mechanism.OnClosed, cover.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(mechanism.OnClosed, tape.SetActive, false);
        }
    }
}
