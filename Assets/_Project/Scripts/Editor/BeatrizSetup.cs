#nullable enable

using Aurora.Gameplay;
using Aurora.Narrative;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Setup/F2-02 Beatriz": import settings of her pixel art, the PFB_Beatriz prefab,
    /// her first-light conversation and the "BeatrizPlayground" subtree of the sandbox (hints in
    /// RoomA and RoomB, a ghost passage in RoomB). Idempotent; only rebuilds its own objects.
    /// </summary>
    public static class BeatrizSetup
    {
        private const string SpritePath = "Assets/_Project/Art/Sprites/SPR_Beatriz_";
        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_Beatriz.prefab";
        private const string DialoguePath = "Assets/_Project/Data/Narrative/SO_Dialogue_BeatrizFirstLight.asset";
        private const string UnlitSpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string TomasPrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const string PlaygroundName = "BeatrizPlayground";
        private const string PassageFlag = "sandbox.f2_02.passagem";
        private const string ScrewdriverFlag = "sandbox.f1_05.pickup.screwdriver";
        private const string EnvironmentLayer = "Environment";

        private const float RoomAOriginX = RoomPlaygroundBuilder.PlaygroundOriginX;
        private const float RoomBOriginX = RoomAOriginX + 30f;

        private static readonly Color WallColor = new(0.30f, 0.30f, 0.30f);
        private static readonly Color GapColor = new(0.06f, 0.06f, 0.06f);
        private static readonly Color HintColor = new(0.78f, 0.78f, 0.78f);

        [MenuItem("Aurora/Setup/F2-02 Beatriz")]
        public static void Run()
        {
            var floating = ImportSprite("Float");
            var pointing = ImportSprite("Point");
            var human = ImportSprite("Human");

            DialogueSetup.RegisterFlag(BeatrizController.FirstLightFlag, "The lantern's focus showed Beatriz as she was, for the first time.");
            DialogueSetup.RegisterFlag(PassageFlag);
            var dialogue = SetUpFirstLightDialogue();
            AssetDatabase.SaveAssets();

            var prefab = BuildPrefab(floating, pointing, human, dialogue);
            BuildPlayground(prefab);
            FlagKeysGenerator.Generate();
            Debug.Log("[BeatrizSetup] F2-02 Beatriz set up.");
        }

        private static Sprite ImportSprite(string pose)
        {
            var path = $"{SpritePath}{pose}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f; // same as Tomás
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Provisional words: the real scene belongs to the prologue (F5-01).</summary>
        private static DialogueGraph SetUpFirstLightDialogue()
        {
            const string keys = "beatriz.luz.primeira.";
            var graph = DialogueSetup.GetOrCreate<DialogueGraph>(DialoguePath);
            graph.Configure("beatriz.primeira_luz", new[]
            {
                DialogueSetup.Line("luz", "beatriz", "neutral", keys + "1", "ver"),
                DialogueSetup.Line("ver", "tomas", "scared", keys + "2", "quase"),
                DialogueSetup.Line("quase", "beatriz", "sad", keys + "3", DialogueGraph.End)
            });
            EditorUtility.SetDirty(graph);
            return graph;
        }

        private static GameObject BuildPrefab(Sprite floating, Sprite pointing, Sprite human, DialogueGraph dialogue)
        {
            var tomasMaterial = AssetDatabase.LoadAssetAtPath<GameObject>(TomasPrefabPath).GetComponentInChildren<SpriteRenderer>().sharedMaterial;
            var root = new GameObject("PFB_Beatriz");
            try
            {
                var body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                var renderer = body.AddComponent<SpriteRenderer>();
                renderer.sprite = floating;
                renderer.sharedMaterial = tomasMaterial;
                renderer.sortingOrder = 4; // just behind Tomás (5)

                var visual = root.AddComponent<BeatrizVisual>();
                visual.Configure(renderer, CreateSparks(root.transform), CreateGlow(root.transform), floating, pointing, human);
                root.AddComponent<BeatrizController>().Configure(dialogue, new[] { "beatriz.luz.1", "beatriz.luz.2", "beatriz.luz.3" });
                root.AddComponent<SpeakerAnchor>().Configure(BeatrizController.SpeakerId, new Vector2(0f, 0.3f));
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Light2D CreateGlow(Transform parent)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            var glow = go.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = Color.white;
            glow.intensity = 0.45f;
            glow.pointLightInnerRadius = 0f;
            glow.pointLightOuterRadius = 0.9f;
            return glow;
        }

        /// <summary>Single grey pixels drifting up off her, the size of her own pixels.</summary>
        private static ParticleSystem CreateSparks(Transform parent)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(parent, false);
            var sparks = go.AddComponent<ParticleSystem>();

            var main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.02f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.78f, 0.78f, 0.8f), new Color(0.49f, 0.43f, 0.5f, 0.6f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var emission = sparks.emission;
            emission.rateOverTime = 9f;

            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.14f, 0.3f, 0f);

            var velocity = sparks.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var fade = sparks.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMaterialPath);
            renderer.sortingOrder = 4;
            return sparks;
        }

        private static void BuildPlayground(GameObject prefab)
        {
            if (!RoomPlaygroundBuilder.TryPrepareSandboxScene())
                return;

            var existing = GameObject.Find(PlaygroundName);
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject(PlaygroundName).transform;
            var beatriz = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            beatriz.transform.position = new Vector3(RoomAOriginX + 11.4f, 1f, 0f);

            // RoomA: the tools come first while he has none; otherwise the thing the lantern changes.
            CreateHint(root, "Hint_ToolRoom", new Vector2(RoomAOriginX + 2.2f, 1.2f), 5, "beatriz.dica.ferramentas",
                new DialogueCondition { Type = DialogueConditionType.FlagEquals, Key = ScrewdriverFlag, Value = 0 });
            CreateHint(root, "Hint_PastLayer", new Vector2(RoomAOriginX + 14f, 1.3f), 1, "beatriz.dica.lanterna");

            // RoomB: a wall only she can cross.
            var wallX = RoomBOriginX + 18f;
            var wall = new GameObject("Wall_Blocked") { layer = LayerMask.NameToLayer(EnvironmentLayer) };
            wall.transform.SetParent(root);
            wall.transform.position = new Vector3(wallX, 2.2f, 0f);
            var wallSize = new Vector2(0.4f, 4f);
            wall.AddComponent<BoxCollider2D>().size = wallSize;
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", wall.transform, Vector2.zero, wallSize, WallColor, 1f);

            var passageGo = new GameObject("GhostPassage");
            passageGo.transform.SetParent(root);
            passageGo.transform.position = new Vector3(wallX - 0.45f, 1.1f, 0f);
            var box = passageGo.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.5f, 1.2f);
            RoomPlaygroundBuilder.CreateColoredQuad("Visual_Gap", passageGo.transform, new Vector2(0.14f, 0f), new Vector2(0.12f, 0.5f), GapColor, 1f);
            var exit = new GameObject("Exit").transform;
            exit.SetParent(passageGo.transform);
            exit.localPosition = new Vector3(1.1f, 0f, 0f);

            var passage = passageGo.AddComponent<GhostPassage>();
            passage.Configure(exit, PassageFlag);
            UnityEventTools.AddBoolPersistentListener(passage.OnOpened, wall.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(passage.OnClosed, wall.SetActive, true);

            CreateHint(root, "Hint_Passage", passageGo.transform.position, 5, "beatriz.dica.passagem",
                new DialogueCondition { Type = DialogueConditionType.FlagEquals, Key = PassageFlag, Value = 0 });

            var sandbox = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sandbox);
            EditorSceneManager.SaveScene(sandbox);
        }

        private static void CreateHint(Transform root, string name, Vector2 position, int priority, string lineKey, params DialogueCondition[] conditions)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            go.transform.position = position;
            RoomPlaygroundBuilder.CreateColoredQuad("Visual", go.transform, Vector2.zero, new Vector2(0.08f, 0.08f), HintColor, 1f);
            go.AddComponent<HintPoint>().Configure(priority, lineKey, lineKey + ".clara", conditions);
        }
    }
}
