#nullable enable

using System.Collections.Generic;
using System.Linq;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Narrative;
using Aurora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F2-01 Dialogue": import settings of the dialogue art, the speakers, the
    /// test conversation, the Dialogue panel and the balloon in Boot, Tomás's balloon anchor and
    /// the "DialoguePlayground" subtree inside the sandbox's RoomA. Idempotent: it only ever
    /// rebuilds its own objects. Texts live in the Gameplay String Table, never here.
    /// </summary>
    public static class DialogueSetup
    {
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string ArtFolder = "Assets/_Project/UI/Dialogue/Art";
        private const string NarrativeFolder = "Assets/_Project/Data/Narrative";
        private const string CatalogPath = NarrativeFolder + "/SO_SpeakerCatalog.asset";
        private const string GraphPath = NarrativeFolder + "/SO_DialogueGraph_Example.asset";
        private const string ThemePath = "Assets/_Project/UI/Themes/Aurora.tss";
        private const string HudPanelSettingsPath = "Assets/_Project/UI/SO_HUDPanelSettings.asset";
        private const string DialoguePanelSettingsPath = "Assets/_Project/UI/SO_DialoguePanelSettings.asset";
        private const string DialogueUxmlPath = "Assets/_Project/UI/Dialogue/UXML_Dialogue.uxml";
        private const string BubbleUxmlPath = "Assets/_Project/UI/Dialogue/UXML_AmbientBubble.uxml";
        private const string ThoughtEventPath = "Assets/_Project/Data/Events/SO_TomasThought.asset";
        private const string TomasPrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const string PlaygroundName = "DialoguePlayground";
        private const string ToneFlag = "sandbox.f2_01.tom";

        private static readonly Color GhostColor = new(0.624f, 0.769f, 0.780f); // --aurora-ghost

        [MenuItem("Aurora/Setup/F2-01 Dialogue")]
        public static void Run()
        {
            ConfigureArt();
            var speakers = new[]
            {
                SetUpSpeaker("tomas", "Tomas", "Neutral", "Scared", "Determined"),
                SetUpSpeaker("beatriz", "Beatriz", "Neutral", "Amused", "Sad")
            };
            var catalog = GetOrCreate<SpeakerCatalog>(CatalogPath);
            catalog.SetSpeakers(speakers);
            EditorUtility.SetDirty(catalog);

            var graph = SetUpTestGraph();
            RegisterFlag(ToneFlag);
            var panelSettings = SetUpPanelSettings();
            AssetDatabase.SaveAssets();

            SetUpTomasPrefab();
            SetUpBoot(catalog, panelSettings);
            BuildPlayground(graph);
            FlagKeysGenerator.Generate();
            Debug.Log("[DialogueSetup] F2-01 dialogue set up.");
        }

        private static void ConfigureArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f; // UI Toolkit scales 9-slices by it
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                // The card is drawn ~1480 px wide; everything else is at most ~480.
                importer.maxTextureSize = path.EndsWith("SPR_DialogueCard.png") ? 2048 : 512;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        private static SpeakerDefinition SetUpSpeaker(string id, string artName, params string[] variants)
        {
            var portraits = new List<SpeakerDefinition.Portrait>();
            foreach (var variant in variants)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/SPR_Portrait{artName}_{variant}.png");
                if (sprite == null)
                    Debug.LogWarning($"[DialogueSetup] Missing portrait {artName}/{variant}.");
                else
                    portraits.Add(new SpeakerDefinition.Portrait { Variant = variant.ToLowerInvariant(), Sprite = sprite });
            }

            var speaker = GetOrCreate<SpeakerDefinition>($"{NarrativeFolder}/SO_Speaker_{artName}.asset");
            speaker.Configure(id, $"speaker.{id}.name", portraits);
            EditorUtility.SetDirty(speaker);
            return speaker;
        }

        /// <summary>Sandbox conversation: two answers set a flag that changes the last line. Not story content.</summary>
        private static DialogueGraph SetUpTestGraph()
        {
            const string keys = "dialogo.teste.";
            var question = Line("pergunta", "beatriz", "neutral", keys + "pergunta", string.Empty);
            question.Choices.Add(Choice(keys + "escolha.verdade", "verdade", 1));
            question.Choices.Add(Choice(keys + "escolha.curta", "curta", 2));

            var endTruth = Line("fim_verdade", "beatriz", "sad", keys + "fim_verdade", "fim_curta");
            endTruth.Conditions.Add(ToneIs(1));
            var endShort = Line("fim_curta", "beatriz", "amused", keys + "fim_curta", DialogueGraph.End);
            endShort.Conditions.Add(ToneIs(2));

            var graph = GetOrCreate<DialogueGraph>(GraphPath);
            graph.Configure("teste.beatriz", new[]
            {
                Line("ola", "beatriz", "amused", keys + "ola", "quem"),
                Line("quem", "tomas", "scared", keys + "quem", "pergunta"),
                question,
                Line("verdade", "beatriz", "sad", keys + "verdade", "continuar"),
                Line("curta", "beatriz", "amused", keys + "curta", "continuar"),
                Line("continuar", "tomas", "determined", keys + "continuar", "fim_verdade"),
                endTruth,
                endShort
            });
            EditorUtility.SetDirty(graph);
            return graph;
        }

        private static DialogueNode Line(string id, string speaker, string portrait, string key, string next) => new()
        {
            Id = id, SpeakerId = speaker, PortraitVariant = portrait, LineKey = key, NextId = next
        };

        private static DialogueChoice Choice(string key, string next, int tone)
        {
            var choice = new DialogueChoice { TextKey = key, NextId = next };
            choice.Effects.Add(new DialogueEffect { Type = DialogueEffectType.SetFlag, FlagKey = ToneFlag, FlagValue = tone });
            return choice;
        }

        private static DialogueCondition ToneIs(int value) => new()
        {
            Type = DialogueConditionType.FlagEquals, Key = ToneFlag, Value = value
        };

        private static void RegisterFlag(string key)
        {
            var registry = AssetDatabase.LoadAssetAtPath<FlagRegistry>(FlagKeysGenerator.RegistryPath);
            if (registry == null || registry.Entries.Any(e => e.Key == key))
                return;

            registry.SetEntries(registry.Entries.Append(new FlagRegistry.Entry { Key = key, Description = "Sandbox / test flag." }).ToList());
            EditorUtility.SetDirty(registry);
        }

        /// <summary>uispec.md §4: one panel per layer. Dialogue sits above the HUD (0) and below the overlays (10).</summary>
        private static PanelSettings SetUpPanelSettings()
        {
            var settings = GetOrCreate<PanelSettings>(DialoguePanelSettingsPath);
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 0.5f;
            settings.sortingOrder = 5;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static void SetUpTomasPrefab()
        {
            var contents = PrefabUtility.LoadPrefabContents(TomasPrefabPath);
            try
            {
                if (contents.TryGetComponent<SpeakerAnchor>(out _))
                    return;

                // Just above the standing collider, in the prefab's own units.
                var box = contents.GetComponent<BoxCollider2D>();
                var top = box.offset.y + box.size.y * 0.5f;
                contents.AddComponent<SpeakerAnchor>().Configure("tomas", new Vector2(0f, top + 0.15f));
                PrefabUtility.SaveAsPrefabAsset(contents, TomasPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void SetUpBoot(SpeakerCatalog catalog, PanelSettings dialogueSettings)
        {
            var open = SceneManager.GetSceneByPath(BootScenePath);
            var wasOpen = open.isLoaded;
            var boot = wasOpen ? open : EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);

            // By component type name: Aurora.Editor does not reference Aurora.Input.
            var bootstrap = boot.GetRootGameObjects()
                .FirstOrDefault(r => r.GetComponents<Component>().Any(c => c != null && c.GetType().Name == "GameBootstrap"));
            if (bootstrap == null)
                Debug.LogError("[DialogueSetup] No GameBootstrap in Boot.unity.");
            else
                GetOrAdd<NarrativeBootstrap>(bootstrap);

            var dialogue = SetUpDocument(boot, "Dialogue", dialogueSettings, DialogueUxmlPath);
            var dialogueSo = new SerializedObject(GetOrAdd<DialoguePanel>(dialogue));
            dialogueSo.FindProperty("_speakers").objectReferenceValue = catalog;
            dialogueSo.ApplyModifiedPropertiesWithoutUndo();

            var hudSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(HudPanelSettingsPath);
            var bubble = SetUpDocument(boot, "AmbientBubble", hudSettings, BubbleUxmlPath);
            var bubbleSo = new SerializedObject(GetOrAdd<AmbientBubblePanel>(bubble));
            bubbleSo.FindProperty("_thoughtEvent").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEventString>(ThoughtEventPath);
            bubbleSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);
            if (!wasOpen)
                EditorSceneManager.CloseScene(boot, removeScene: true);
        }

        private static GameObject SetUpDocument(Scene scene, string name, PanelSettings settings, string uxmlPath)
        {
            var go = scene.GetRootGameObjects().FirstOrDefault(r => r.name == name);
            if (go == null)
            {
                go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
            }

            var document = GetOrAdd<UIDocument>(go);
            document.panelSettings = settings;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
            return go;
        }

        /// <summary>Inside RoomA's space (free spots left of its spawn) but owned by this subtree.</summary>
        private static void BuildPlayground(DialogueGraph graph)
        {
            if (!RoomPlaygroundBuilder.TryPrepareSandboxScene())
                return;

            var existing = GameObject.Find(PlaygroundName);
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject(PlaygroundName);
            root.transform.position = new Vector3(RoomPlaygroundBuilder.PlaygroundOriginX, 0f, 0f);

            // Beatriz herself arrives in F2-02; this stands in for her.
            var talk = CreateZone(root.transform, "Talk_Beatriz", new Vector2(8f, 1.5f), new Vector2(0.5f, 1.2f), 0.8f);
            talk.AddComponent<DialogueTrigger>().Configure(graph);
            talk.AddComponent<SpeakerAnchor>().Configure("beatriz", new Vector2(0f, 0.75f));

            var ambient = CreateZone(root.transform, "Ambient_Beatriz", new Vector2(10f, 1.5f), new Vector2(1.2f, 1.6f), 0.15f);
            ambient.AddComponent<AmbientLineTrigger>().Configure(new AmbientLine("beatriz", "ambiente.teste.beatriz", 1, 3.5f));

            var sandbox = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sandbox);
            EditorSceneManager.SaveScene(sandbox);
        }

        private static GameObject CreateZone(Transform parent, string name, Vector2 position, Vector2 size, float alpha)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = position;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, Vector2.zero, size, GhostColor, alpha);
            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component =>
            go.TryGetComponent<T>(out var component) ? component : go.AddComponent<T>();

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
