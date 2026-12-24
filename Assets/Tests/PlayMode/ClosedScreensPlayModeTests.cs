#nullable enable

using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aurora.Tests.PlayMode
{
    // A closed screen must let the mouse through. In a build, a scene's screens are on their own copy of
    // the panel, possibly above the menus: a merely transparent backpack left the pause menu dead to it.
    public class ClosedScreensPlayModeTests
    {
        [UnityTest]
        public IEnumerator ClosedScreen_NeverCatchesTheMouse([Values(
            "Backpack/UXML_Backpack", "GuestBook/UXML_GuestBook", "Dialogue/UXML_Dialogue", "Cutscene/UXML_Cutscene",
            "Caught/UXML_Caught", "HUD/UXML_Hud", "Menu/UXML_Menus")] string screen)
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"Assets/_Project/UI/{screen}.uxml");
            Assert.IsNotNull(tree, screen);
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_OverlayPanelSettings.asset"));
            var gameObject = new GameObject("ClosedScreen");
            gameObject.SetActive(false);
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = tree;
            gameObject.SetActive(true);
            var root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore; // as every screen does when enabled
            root.style.flexGrow = 1;
            yield return null;
            yield return null;

            var size = root.panel.visualTree.worldBound.size;
            Assert.Greater(size.x, 100f, "laid out");
            VisualElement? caught = null;
            for (var x = 0.05f; x < 1f && caught == null; x += 0.05f)
            for (var y = 0.05f; y < 1f && caught == null; y += 0.05f)
                caught = root.panel.Pick(new Vector2(x * size.x, y * size.y));

            Object.Destroy(gameObject);
            Object.Destroy(settings);
            Assert.IsNull(caught, caught == null ? "" : $"'{caught.name}' ({string.Join(" ", caught.GetClasses())}) catches the mouse");
        }
    }
}
