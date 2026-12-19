using System.Linq;
using Aurora.Hotel;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    /// <summary>Walking off the end of a room leaves Tomás outside the confined camera: he just vanishes.</summary>
    public class SandboxRoomWallsTests
    {
        [TestCase("Assets/Tests/Scenes/SCN_PrototypeSandbox.unity")]
        [TestCase("Assets/Tests/Scenes/SCN_SandboxAnnex.unity")]
        public void EveryRoom_HasASolidWallAtBothEnds(string scenePath)
        {
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var rooms = roots.SelectMany(r => r.GetComponentsInChildren<Room>(true)).ToArray();
                Assert.IsNotEmpty(rooms);

                foreach (var room in rooms)
                {
                    var area = room.GetComponent<BoxCollider2D>();
                    var left = room.transform.position.x + area.offset.x - area.size.x / 2f;
                    var walls = room.GetComponentsInChildren<BoxCollider2D>(true)
                        .Where(c => !c.isTrigger && c.gameObject.layer == LayerMask.NameToLayer("Environment"))
                        .ToArray();

                    Assert.IsTrue(walls.Any(w => Mathf.Abs(RightOf(w) - left) < 0.05f), $"{room.name}: no wall on the left");
                    Assert.IsTrue(walls.Any(w => Mathf.Abs(LeftOf(w) - (left + area.size.x)) < 0.05f), $"{room.name}: no wall on the right");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static float LeftOf(BoxCollider2D c) => c.transform.position.x + c.offset.x - c.size.x / 2f;
        private static float RightOf(BoxCollider2D c) => c.transform.position.x + c.offset.x + c.size.x / 2f;
    }
}
