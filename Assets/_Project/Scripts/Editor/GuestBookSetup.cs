#nullable enable

using System.Linq;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F2-03 Guest Book": import settings of the photographs and the book, the
    /// memory and book data, the book in Boot, and the sandbox's "MemoryPlayground" (three
    /// fragments, a note, a guest and a scene in the past, all in RoomA). Idempotent; only
    /// rebuilds its own objects. Texts live in the Gameplay String Table, never here.
    /// </summary>
    public static class GuestBookSetup
    {
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string MemoryArt = "Assets/_Project/Art/Memories/";
        private const string BookArt = "Assets/_Project/UI/GuestBook/Art/";
        private const string FragmentSpritePath = "Assets/_Project/Art/Sprites/SPR_PhotoFragment.png";
        private const string BookUxmlPath = "Assets/_Project/UI/GuestBook/UXML_GuestBook.uxml";
        private const string OverlayPanelSettingsPath = "Assets/_Project/UI/SO_OverlayPanelSettings.asset";
        private const string DataFolder = "Assets/_Project/Data/Memories";
        private const string EventsFolder = "Assets/_Project/Data/Events/";
        private const string RoomsFolder = "Assets/_Project/Data/Rooms/";
        private const string PlaygroundName = "MemoryPlayground";

        private const float RoomX = RoomPlaygroundBuilder.PlaygroundOriginX;
        private const float PastWidth = 7.8f;
        private const float PastHeight = 5f;

        private static readonly Color PastEdgeColor = new(0.17f, 0.14f, 0.11f);
        private static readonly Color PastDoorColor = new(0.94f, 0.89f, 0.80f);
        private static readonly Color NoteColor = new(0.78f, 0.78f, 0.78f);

        [MenuItem("Aurora/Setup/F2-03 Guest Book")]
        public static void Run()
        {
            ImportArt();
            if (!AssetDatabase.IsValidFolder(DataFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Memories");

            var tomas = DialogueSetup.GetOrCreate<MemoryDefinition>($"{DataFolder}/SO_Memory_Tomas.asset");
            tomas.Configure("tomas", "todas", MemoryKind.Tomas, "memoria.tomas.titulo", Enumerable.Range(1, 5).Select(TomasFragment));
            // Sandbox only: the same first photographs, so three are enough to see a scene.
            var test = DialogueSetup.GetOrCreate<MemoryDefinition>($"{DataFolder}/SO_Memory_SandboxTest.asset");
            test.Configure("teste", "sandbox", MemoryKind.Tomas, "memoria.tomas.titulo", Enumerable.Range(1, 3).Select(TomasFragment));

            var beatriz = Entry("Beatriz", "beatriz", GuestBookEntryKind.Guest, "beatriz.nome.lido", true,
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Dialogue/Art/SPR_PortraitBeatriz_Neutral.png"));
            var testGuest = Entry("SandboxGuest", "teste_hospede", GuestBookEntryKind.Guest, "sandbox.f2_03.hospede", false, null);
            var testNote = Entry("SandboxNote", "teste_nota", GuestBookEntryKind.FatherNote, "sandbox.f2_03.nota", false, null);

            var rooms = new ScriptableObject[]
            {
                PlanRoom("SO_ToolRoom", "sala.teste.ferramentas", 0, new Rect(0.08f, 0.40f, 0.22f, 0.22f)),
                PlanRoom("SO_RoomA", "sala.teste.a", 0, new Rect(0.30f, 0.40f, 0.32f, 0.22f)),
                PlanRoom("SO_RoomB", "sala.teste.b", 0, new Rect(0.62f, 0.18f, 0.28f, 0.22f)),
                PlanRoom("SO_RoomC", "sala.teste.c", 0, new Rect(0.62f, 0.62f, 0.28f, 0.22f)),
                PlanRoom("SO_RoomD", "sala.teste.d", 1, new Rect(0.30f, 0.40f, 0.40f, 0.22f))
            };

            var catalog = DialogueSetup.GetOrCreate<GuestBookCatalog>("Assets/_Project/Data/SO_GuestBookCatalog.asset");
            catalog.Configure(new[] { test, tomas }, new[] { beatriz, testGuest, testNote }, rooms);
            var openRequested = DialogueSetup.GetOrCreate<GameEventString>(EventsFolder + "SO_GuestBookOpenRequested.asset");

            foreach (var asset in new Object[] { tomas, test, catalog })
                EditorUtility.SetDirty(asset);
            DialogueSetup.RegisterFlag("beatriz.nome.lido", "Her name can be read in the guest book (F6-06); blank until then.");
            foreach (var flag in new[] { "sandbox.f2_03.hospede", "sandbox.f2_03.nota" })
                DialogueSetup.RegisterFlag(flag);
            AssetDatabase.SaveAssets();

            SetUpBoot(catalog, openRequested);
            BuildPlayground(test, testGuest, testNote, openRequested);
            FlagKeysGenerator.Generate();
            Debug.Log("[GuestBookSetup] F2-03 guest book set up.");
        }

        private static void ImportArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MemoryArt.TrimEnd('/'), BookArt.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var isRoom = path.Contains("SPR_PastRoom_");
                Import(path, isRoom ? 2048 : path.Contains("SPR_GuestBook") ? 1024 : 512, isRoom ? 1024f / PastHeight : 100f, FilterMode.Bilinear);
            }

            Import(FragmentSpritePath, 64, 100f, FilterMode.Point);
        }

        private static void Import(string path, int maxSize, float pixelsPerUnit, FilterMode filter)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = filter;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = filter == FilterMode.Point ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static MemoryFragment TomasFragment(int number) => new()
        {
            TitleKey = $"memoria.tomas.{number}.titulo",
            TextKey = $"memoria.tomas.{number}.texto",
            Photo = AssetDatabase.LoadAssetAtPath<Sprite>($"{MemoryArt}SPR_Memory_Tomas_{number}.png")
        };

        private static GuestBookEntry Entry(string assetName, string id, GuestBookEntryKind kind, string flag, bool blank, Sprite? photo)
        {
            var entry = DialogueSetup.GetOrCreate<GuestBookEntry>($"{DataFolder}/SO_GuestBookEntry_{assetName}.asset");
            entry.Configure(id, kind, $"livro.{id}.titulo", $"livro.{id}.texto", photo, flag, blank);
            EditorUtility.SetDirty(entry);
            return entry;
        }

        private static RoomDefinition PlanRoom(string assetName, string nameKey, int floor, Rect rect)
        {
            var room = AssetDatabase.LoadAssetAtPath<RoomDefinition>($"{RoomsFolder}{assetName}.asset");
            room.ConfigurePlan(nameKey, floor, rect);
            EditorUtility.SetDirty(room);
            return room;
        }

        private static void SetUpBoot(GuestBookCatalog catalog, GameEventString openRequested)
        {
            var open = SceneManager.GetSceneByPath(BootScenePath);
            var wasOpen = open.isLoaded;
            var boot = wasOpen ? open : EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);

            var go = DialogueSetup.SetUpDocument(boot, "GuestBook", AssetDatabase.LoadAssetAtPath<PanelSettings>(OverlayPanelSettingsPath), BookUxmlPath);
            var so = new SerializedObject(DialogueSetup.GetOrAdd<GuestBookScreen>(go));
            so.FindProperty("_catalog").objectReferenceValue = catalog;
            so.FindProperty("_openRequested").objectReferenceValue = openRequested;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);
            if (!wasOpen)
                EditorSceneManager.CloseScene(boot, removeScene: true);
        }

        private static void BuildPlayground(MemoryDefinition memory, GuestBookEntry guest, GuestBookEntry note, GameEventString openRequested)
        {
            if (!RoomPlaygroundBuilder.TryPrepareSandboxScene())
                return;

            var existing = GameObject.Find(PlaygroundName);
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject(PlaygroundName).transform;

            // Along RoomA, in the gaps between the other playgrounds' things.
            CreateFragment(root, memory, 0, RoomX + 4f);
            CreateFragment(root, memory, 1, RoomX + 6f);
            CreateFragment(root, memory, 2, RoomX + 16.4f);
            CreatePage(root, "Note_Father", note, RoomX + 3f, openRequested);
            CreatePage(root, "Page_Guest", guest, RoomX + 5f, openRequested);
            CreateMemoryScene(root, memory);

            var sandbox = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sandbox);
            EditorSceneManager.SaveScene(sandbox);
        }

        private static void CreateFragment(Transform root, MemoryDefinition memory, int index, float x)
        {
            var go = CreatePickUpObject(root, $"Fragment_{index + 1}", x);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FragmentSpritePath);
            renderer.sortingOrder = -1;
            go.AddComponent<MemoryFragmentPickUp>().Configure(memory, index);
        }

        private static void CreatePage(Transform root, string name, GuestBookEntry entry, float x, GameEventString openRequested)
        {
            var go = CreatePickUpObject(root, name, x);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, Vector2.zero, new Vector2(0.14f, 0.18f), NoteColor, 1f);
            go.AddComponent<GuestBookPickUp>().Configure(entry, openRequested);
        }

        private static GameObject CreatePickUpObject(Transform root, string name, float x)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            go.transform.position = new Vector3(x, 0.72f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.4f, 0.6f);
            return go;
        }

        /// <summary>The reception in its golden days, over the left half of RoomA, closed at both ends.</summary>
        private static void CreateMemoryScene(Transform root, MemoryDefinition memory)
        {
            var scene = new GameObject("MemoryScene_Reception");
            scene.transform.SetParent(root);
            scene.transform.position = new Vector3(RoomX + 7.5f, 0f, 0f);

            var past = new GameObject("Past");
            past.transform.SetParent(scene.transform, false);
            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(past.transform, false);
            backdrop.transform.localPosition = new Vector3(0f, PastHeight / 2f, 0f);
            var renderer = backdrop.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MemoryArt + "SPR_PastRoom_Reception.png");
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            renderer.sortingOrder = 1; // over everything of the present, behind Tomás (5)

            foreach (var side in new[] { -1f, 1f })
            {
                // Wide enough to cover the room beyond, from the edge of the picture outwards.
                var wall = new GameObject(side < 0f ? "Wall_Left" : "Wall_Right") { layer = LayerMask.NameToLayer("Environment") };
                wall.transform.SetParent(past.transform, false);
                wall.transform.localPosition = new Vector3(side * (PastWidth / 2f + 3f), PastHeight / 2f, 0f);
                var size = new Vector2(6f, PastHeight);
                wall.AddComponent<BoxCollider2D>().size = size;
                RoomPlaygroundBuilder.CreateColoredQuad("Visual", wall.transform, Vector2.zero, size, PastEdgeColor, 1f);
                wall.GetComponentInChildren<SpriteRenderer>().sortingOrder = 2;
            }

            var entry = new GameObject("Entry").transform;
            entry.SetParent(past.transform, false);
            entry.localPosition = new Vector3(-PastWidth / 2f + 0.8f, 0.78f, 0f);

            var exitGo = new GameObject("Exit_Light");
            exitGo.transform.SetParent(past.transform, false);
            exitGo.transform.localPosition = new Vector3(PastWidth / 2f - 0.3f, 0.95f, 0f);
            var exit = exitGo.AddComponent<BoxCollider2D>();
            exit.isTrigger = true;
            exit.size = new Vector2(0.5f, 1.1f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", exitGo.transform, Vector2.zero, exit.size, PastDoorColor, 0.75f);
            exitGo.GetComponentInChildren<SpriteRenderer>().sortingOrder = 2;

            scene.AddComponent<MemoryScene>().Configure(memory, past, entry, exit,
                AssetDatabase.LoadAssetAtPath<GameEvent>(EventsFolder + "SO_RoomFadeOutRequested.asset"),
                AssetDatabase.LoadAssetAtPath<GameEvent>(EventsFolder + "SO_RoomFadeInRequested.asset"));
        }
    }
}
