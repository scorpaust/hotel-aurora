#nullable enable

using System.Linq;
using Aurora.Core;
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
    /// "Aurora/Setup/F4-02 Controls and Accessibility": puts the controls screen, the UI scale and the
    /// threat arrows on Boot, and tells the balloons who the speakers are. Idempotent.
    /// </summary>
    public static class AccessibilitySetup
    {
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string Ui = "Assets/_Project/UI/";

        [MenuItem("Aurora/Setup/F4-02 Controls and Accessibility")]
        public static void Run()
        {
            var open = SceneManager.GetSceneByPath(BootPath);
            var wasOpen = open.isLoaded;
            var scene = wasOpen ? open : EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Additive);

            var menus = Root(scene, "Menus");
            DialogueSetup.GetOrAdd<ControlsScreen>(menus);
            // Each panel's largest fixed piece: menus and book, conversation card, HUD (nothing that wide).
            DialogueSetup.GetOrAdd<UiScaler>(menus).Configure(new[]
            {
                Panel("SO_HUDPanelSettings", 1280f, 720f),
                Panel("SO_DialoguePanelSettings", 1520f, 800f),
                Panel("SO_OverlayPanelSettings", 1700f, 880f),
                Panel("SO_MainMenuPanelSettings", 1700f, 880f)
            });
            DialogueSetup.GetOrAdd<ThreatArrows>(Root(scene, "HUD"));

            var bubble = new SerializedObject(Root(scene, "AmbientBubble").GetComponent<AmbientBubblePanel>());
            var guid = AssetDatabase.FindAssets("t:SpeakerCatalog", new[] { "Assets/_Project/Data" }).Single();
            bubble.FindProperty("_speakers").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpeakerCatalog>(AssetDatabase.GUIDToAssetPath(guid));
            bubble.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, removeScene: true);
            Debug.Log("[AccessibilitySetup] F4-02 set up.");
        }

        private static GameObject Root(Scene scene, string name) => scene.GetRootGameObjects().First(o => o.name == name);

        private static UiScaler.Entry Panel(string asset, float width, float height) => new()
        {
            Panel = AssetDatabase.LoadAssetAtPath<PanelSettings>($"{Ui}{asset}.asset"),
            Needs = new Vector2(width, height)
        };
    }
}
