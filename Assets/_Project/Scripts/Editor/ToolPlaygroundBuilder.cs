#nullable enable

using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using Aurora.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.Editor
{
    /// <summary>
    /// F1-05 test area inside the one sandbox (rules.md §6). Only ever destroys and rebuilds
    /// its own "ToolPlayground" subtree. Reached through a real door: Door_ToToolRoom sits
    /// physically inside RoomPlayground's RoomA (but belongs to this subtree), so entering
    /// goes through the RoomTransitionController exactly like gameplay does — no camera
    /// hacks on another builder's objects.
    ///
    /// Also creates the F1-05 data it needs (4 tool/key-item SOs, the thought event, overlay
    /// panel settings) and adds ToolBelt to the Tomás prefab, all idempotently.
    /// </summary>
    public static class ToolPlaygroundBuilder
    {
        private const string RootName = "ToolPlayground";
        private const string ItemsFolder = "Assets/_Project/Data/Items";
        private const string ThoughtEventPath = "Assets/_Project/Data/Events/SO_TomasThought.asset";
        private const string TomasPrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const string ThemePath = "Assets/_Project/UI/Themes/Aurora.tss";
        private const string HudPanelSettingsPath = "Assets/_Project/UI/SO_HUDPanelSettings.asset";
        private const string OverlayPanelSettingsPath = "Assets/_Project/UI/SO_OverlayPanelSettings.asset";
        private const string BackpackUxmlPath = "Assets/_Project/UI/Backpack/UXML_Backpack.uxml";
        private const string ToastUssPath = "Assets/_Project/UI/HUD/USS_ThoughtToast.uss";

        private const float ToolRoomOriginX = 150f; // clear of RoomPlayground (40-112) and the Annex (200)
        private const string ToolRoomId = "ToolRoom";
        private const string ToolRoomSpawnId = "Spawn_Tool";

        private static readonly Color RoomColor = new(0.494f, 0.122f, 0.122f); // --aurora-blood
        private static readonly Color ScrewdriverColor = new(0.722f, 0.541f, 0.243f); // --aurora-brass
        private static readonly Color PliersColor = new(0.624f, 0.769f, 0.780f); // --aurora-ghost
        private static readonly Color TapeColor = new(0.106f, 0.09f, 0.078f); // --aurora-ink
        private static readonly Color BrassKeyColor = new(1f, 0.89f, 0.64f); // --aurora-light
        private static readonly Color CoverColor = new(0.478f, 0.361f, 0.165f); // --aurora-brass-dim
        private static readonly Color OpenedColor = new(0.914f, 0.875f, 0.784f); // --aurora-paper

        [MenuItem("Aurora/Level Generator/Build Tool Playground (F1-05)")]
        public static void Build()
        {
            if (!RoomPlaygroundBuilder.TryPrepareSandboxScene())
                return;

            var roomA = GameObject.Find($"{RoomPlaygroundBuilder.RootName}/Room_RoomA");
            if (roomA == null)
            {
                Debug.LogError("[ToolPlaygroundBuilder] RoomPlayground/Room_RoomA not found — run 'Build Room Playground (F1-02)' first.");
                return;
            }

            var screwdriver = GetOrCreateItem("screwdriver", true);
            var pliers = GetOrCreateItem("pliers", true);
            var tape = GetOrCreateItem("electrical_tape", true);
            var brassKey = GetOrCreateItem("brass_key", false);
            var thought = GetOrCreateAsset<GameEventString>(ThoughtEventPath);
            var overlaySettings = GetOrCreateOverlayPanelSettings();
            ApplyThemeToHudPanelSettings();
            EnsureToolBeltOnTomasPrefab();

            var existing = GameObject.Find(RootName);
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject(RootName);
            var roomDefinition = RoomPlaygroundBuilder.CreateRoomDefinition(ToolRoomId, "Tool Room (F1-05)");
            RoomPlaygroundBuilder.CreateRoom(roomDefinition, new Vector2(ToolRoomOriginX, 0f), ToolRoomSpawnId, RoomColor, out var toolRoom);
            toolRoom.transform.SetParent(root.transform);

            // Way in: inside RoomA's space, near its left wall, but owned by this subtree.
            var doorIn = RoomPlaygroundBuilder.CreateConnectionZoneAt(root.transform, "Door_ToToolRoom",
                new Vector2(RoomPlaygroundBuilder.PlaygroundOriginX + 1.5f, 1.3f));
            doorIn.Configure(RoomConnectionType.Door, new RoomDestination(ToolRoomId, ToolRoomSpawnId));

            var doorBack = RoomPlaygroundBuilder.CreateConnectionZoneAt(toolRoom.transform, "Door_Back", new Vector2(0.5f, 1.3f));
            doorBack.Configure(RoomConnectionType.Door, new RoomDestination("RoomA", "Spawn_A"));

            // Left of the spawn (x=12): two mechanisms to try first without tools.
            CreateMechanism(toolRoom.transform, "Panel_NeedsScrewdriver", 4f, screwdriver,
                new[]
                {
                    new DisassembleStep(DisassembleInput.Left, 2),
                    new DisassembleStep(DisassembleInput.Up),
                    new DisassembleStep(DisassembleInput.Confirm)
                },
                "sandbox.f1_05.panel.open", thought);
            CreateMechanism(toolRoom.transform, "Wire_NeedsPliers", 7f, pliers,
                new[]
                {
                    new DisassembleStep(DisassembleInput.Down),
                    new DisassembleStep(DisassembleInput.Confirm, 2)
                },
                "sandbox.f1_05.wire.cut", thought);

            // Right of the spawn: the things to pick up.
            CreatePickUp(toolRoom.transform, "PickUp_Screwdriver", 15f, screwdriver, ScrewdriverColor);
            CreatePickUp(toolRoom.transform, "PickUp_Pliers", 17f, pliers, PliersColor);
            CreatePickUp(toolRoom.transform, "PickUp_ElectricalTape", 19f, tape, TapeColor);
            CreatePickUp(toolRoom.transform, "PickUp_BrassKey", 21f, brassKey, BrassKeyColor);

            // F1-06: checkpoint around the spawn — entering the room through the door saves.
            var checkpointSaved = AssetDatabase.LoadAssetAtPath<GameEvent>(SaveSystemSetup.CheckpointEventPath);
            CreateCheckpoint(toolRoom.transform, 12f, checkpointSaved);

            CreateUi(root.transform, overlaySettings, thought, checkpointSaved);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[ToolPlaygroundBuilder] Build complete: ToolPlayground (door at the left of RoomA -> Room_ToolRoom at x=150).");
        }

        private static ItemDefinition GetOrCreateItem(string id, bool isTool)
        {
            var path = $"{ItemsFolder}/SO_Item_{ToPascal(id)}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null)
            {
                EnsureFolder(ItemsFolder);
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(item, path);
            }

            item.Configure(id, isTool, $"item.{id}.name", $"item.{id}.description", isTool ? $"tomas.missing.{id}" : string.Empty);
            EditorUtility.SetDirty(item);
            return item;
        }

        private static string ToPascal(string id)
        {
            var parts = id.Split('_');
            for (var i = 0; i < parts.Length; i++)
                parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            return string.Concat(parts);
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;
            var parent = System.IO.Path.GetDirectoryName(folder)!.Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }

        /// <summary>uispec.md §4: one panel per layer — the Overlay one sits above the HUD.</summary>
        private static PanelSettings GetOrCreateOverlayPanelSettings()
        {
            var settings = GetOrCreateAsset<PanelSettings>(OverlayPanelSettingsPath);
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 0.5f;
            settings.sortingOrder = 10;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        /// <summary>Aurora.tss imports Unity's default runtime theme, so this only adds the colour tokens.</summary>
        private static void ApplyThemeToHudPanelSettings()
        {
            var hud = AssetDatabase.LoadAssetAtPath<PanelSettings>(HudPanelSettingsPath);
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (hud == null || theme == null || hud.themeStyleSheet == theme)
                return;

            hud.themeStyleSheet = theme;
            EditorUtility.SetDirty(hud);
        }

        private static void EnsureToolBeltOnTomasPrefab()
        {
            var contents = PrefabUtility.LoadPrefabContents(TomasPrefabPath);
            try
            {
                if (contents.GetComponent<ToolBelt>() != null)
                    return;

                contents.AddComponent<ToolBelt>();
                PrefabUtility.SaveAsPrefabAsset(contents, TomasPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void CreateMechanism(Transform room, string name, float localX, ItemDefinition required,
            DisassembleStep[] steps, string flagKey, GameEventString thought)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room);
            go.transform.localPosition = new Vector3(localX, 1.3f, 0f);
            var size = new Vector2(0.9f, 1.2f);
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;

            // What's behind the cover: hidden until the sequence completes.
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Opened", go.transform, Vector2.zero, size, OpenedColor, 1f);
            var opened = go.transform.Find("Visual_Opened").gameObject;
            opened.SetActive(false);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Cover", go.transform, Vector2.zero, size, CoverColor, 1f);
            var cover = go.transform.Find("Visual_Cover").gameObject;

            var mechanism = go.AddComponent<Mechanism>();
            mechanism.Configure(required, steps, flagKey, thought);
            UnityEventTools.AddBoolPersistentListener(mechanism.OnOpened, cover.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(mechanism.OnOpened, opened.SetActive, true);
            // F1-06: a loaded save where it is still closed puts the cover back.
            UnityEventTools.AddBoolPersistentListener(mechanism.OnClosed, cover.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(mechanism.OnClosed, opened.SetActive, false);
        }

        private static void CreatePickUp(Transform room, string name, float localX, ItemDefinition item, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room);
            go.transform.localPosition = new Vector3(localX, 1.0f, 0f);
            var size = new Vector2(0.4f, 0.4f);
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, Vector2.zero, size, color, 1f);

            go.AddComponent<PickUp>().Configure(item, $"sandbox.f1_05.pickup.{item.Id}");
        }

        private static void CreateCheckpoint(Transform room, float localX, GameEvent? onSaved)
        {
            var go = new GameObject("Checkpoint_ToolRoom");
            go.transform.SetParent(room);
            go.transform.localPosition = new Vector3(localX, 1.3f, 0f);
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(3f, 2f);

            // Visible marker (rules.md §6): a faint strip for the trigger, a brass "bell" on top.
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Area", go.transform, Vector2.zero, collider.size, ScrewdriverColor, 0.12f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Bell", go.transform, new Vector2(0f, 1.15f), new Vector2(0.3f, 0.3f), BrassKeyColor, 1f);

            go.AddComponent<Checkpoint>().Configure("ToolRoom", ToolRoomSpawnId, onSaved);
        }

        private static void CreateUi(Transform root, PanelSettings overlaySettings, GameEventString thought, GameEvent? checkpointSaved)
        {
            var backpackGo = new GameObject("UI_Backpack");
            backpackGo.transform.SetParent(root);
            var backpackDoc = backpackGo.AddComponent<UIDocument>();
            backpackDoc.panelSettings = overlaySettings;
            backpackDoc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(BackpackUxmlPath);
            backpackGo.AddComponent<BackpackScreen>();

            var toastGo = new GameObject("UI_ThoughtToast");
            toastGo.transform.SetParent(root);
            var toastDoc = toastGo.AddComponent<UIDocument>();
            toastDoc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(HudPanelSettingsPath);
            var toast = toastGo.AddComponent<ThoughtToastPanel>();
            var so = new SerializedObject(toast);
            so.FindProperty("_thoughtEvent").objectReferenceValue = thought;
            so.FindProperty("_styleSheet").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>(ToastUssPath);
            so.FindProperty("_checkpointEvent").objectReferenceValue = checkpointSaved;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

