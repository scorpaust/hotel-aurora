using System.Collections;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Input;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    public class PlayerControllerTests : InputTestFixture
    {
        private TestInputScope _inputScope;

        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";

        private Keyboard _keyboard = null!;
        private GameObject _instance = null!;

        public override void Setup()
        {
            base.Setup();

            _keyboard = InputSystem.AddDevice<Keyboard>();

            // GameBootstrap's InputService was created before this fixture reset/isolated the
            // Input System for the test; re-register a fresh one so its bindings resolve
            // against the devices this fixture just added.
            _inputScope = TestInputScope.Push();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            _instance = Object.Instantiate(prefab);
        }

        public override void TearDown()
        {
            if (_instance != null)
                Object.Destroy(_instance);

            _inputScope?.Dispose();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator HoldingMoveRight_AdvancesPositionOverTime()
        {
            Assert.IsTrue(Services.TryGet<IGameStateService>(out var gameState));
            Assert.AreEqual(GameState.Playing, gameState.CurrentState);

            var startX = _instance.transform.position.x;

            Press(_keyboard.dKey);
            for (var i = 0; i < 30; i++)
                yield return null;
            Release(_keyboard.dKey);

            Assert.Greater(_instance.transform.position.x, startX);
        }

        [UnityTest]
        public IEnumerator NoInput_DoesNotMove()
        {
            var startPosition = _instance.transform.position;

            for (var i = 0; i < 10; i++)
                yield return null;

            Assert.AreEqual(startPosition, (Vector3)_instance.transform.position);
        }

        [UnityTest]
        public IEnumerator HoldingMoveTowardThinWall_NeverTunnelsThrough()
        {
            const int environmentLayer = 10;

            var wallX = _instance.transform.position.x + 1f;
            var wall = new GameObject("TestThinWall") { layer = environmentLayer };
            var wallCollider = wall.AddComponent<BoxCollider2D>();
            wallCollider.size = new Vector2(0.05f, 2f);
            wall.transform.position = new Vector3(wallX, _instance.transform.position.y, 0f);

            Press(_keyboard.dKey);
            // Walking at ~2.2 u/s for 2s covers ~4.4 units — far more than the 1-unit gap,
            // enough to prove a tunneling regression if the skin-width fix ever regresses.
            for (var i = 0; i < 120; i++)
                yield return null;
            Release(_keyboard.dKey);

            Object.Destroy(wall);

            Assert.LessOrEqual(_instance.transform.position.x, wallX);
        }

        [UnityTest]
        public IEnumerator UnderLowCeiling_ForcesCrouchEvenWithoutCrouchInput()
        {
            const int environmentLayer = 10;
            var animator = _instance.GetComponent<Animator>();
            var playerCollider = _instance.GetComponent<BoxCollider2D>();
            var standingTopY = _instance.transform.position.y + playerCollider.offset.y + playerCollider.size.y / 2f;

            var ceiling = new GameObject("TestCeiling") { layer = environmentLayer };
            var ceilingCollider = ceiling.AddComponent<BoxCollider2D>();
            ceilingCollider.size = new Vector2(2f, 0.3f);
            ceiling.transform.position = new Vector3(_instance.transform.position.x, standingTopY, 0f);

            for (var i = 0; i < 5; i++)
                yield return null;

            Object.Destroy(ceiling);

            Assert.IsTrue(animator.GetBool("IsCrouching"));
        }

        // F3-03: a flight of steps is climbed just by walking into it (side view), and left by walking on.
        [UnityTest]
        public IEnumerator WalkingRightIntoSteps_ClimbsThem_AndWalksOffAtTheTop()
        {
            const int triggerLayer = 11;
            var startPos = _instance.transform.position;

            var zoneObject = new GameObject("TestSteps") { layer = triggerLayer, tag = "Stairs" };
            var zoneCollider = zoneObject.AddComponent<BoxCollider2D>();
            zoneCollider.isTrigger = true;
            zoneCollider.size = new Vector2(2.4f, 1.6f);
            zoneObject.transform.position = startPos + new Vector3(1.1f, 0.5f, 0f);
            var zone = zoneObject.AddComponent<StairZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("_kind").enumValueIndex = (int)StairKind.Steps;
            so.FindProperty("_bottomLocalOffset").vector2Value = new Vector2(-1.1f, -0.5f);
            so.FindProperty("_topLocalOffset").vector2Value = new Vector2(0.9f, 0.5f);
            so.FindProperty("_climbSpeed").floatValue = 4f;
            so.ApplyModifiedPropertiesWithoutUndo();

            Press(_keyboard.dKey);
            for (var i = 0; i < 90; i++)
                yield return null;
            Release(_keyboard.dKey);
            Object.Destroy(zoneObject);

            Assert.Greater(_instance.transform.position.y, startPos.y + 0.9f, "climbed the steps without pressing Up");
            Assert.Greater(_instance.transform.position.x, startPos.x + 1.9f, "and walked off at the top");
            Assert.IsFalse(_instance.GetComponent<Animator>().GetBool("OnStairs"));
        }

        [UnityTest]
        public IEnumerator ClimbingLadderToTop_ThenContinuingUp_ExitsCleanlyOntoGround()
        {
            const int triggerLayer = 11;
            var animator = _instance.GetComponent<Animator>();
            var startPos = _instance.transform.position;

            var zoneObject = new GameObject("TestLadder") { layer = triggerLayer, tag = "Stairs" };
            var zoneCollider = zoneObject.AddComponent<BoxCollider2D>();
            zoneCollider.isTrigger = true;
            zoneCollider.size = new Vector2(1f, 2.2f);
            zoneObject.transform.position = startPos + new Vector3(0f, 1f, 0f);
            var zone = zoneObject.AddComponent<StairZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("_kind").enumValueIndex = (int)StairKind.Ladder;
            so.FindProperty("_bottomLocalOffset").vector2Value = new Vector2(0f, -1f);
            so.FindProperty("_topLocalOffset").vector2Value = new Vector2(0f, 1f);
            so.FindProperty("_climbSpeed").floatValue = 4f;
            so.ApplyModifiedPropertiesWithoutUndo();

            Press(_keyboard.wKey);
            // 2 units at 4 u/s = 0.5s (~30 frames) to reach the top, plus margin to confirm the
            // clean exit (still holding Up past the top should not leave the player stuck there).
            for (var i = 0; i < 90; i++)
                yield return null;
            Release(_keyboard.wKey);

            Object.Destroy(zoneObject);

            Assert.IsFalse(animator.GetBool("OnStairs"), "Should have exited the stair at the top instead of staying pinned there.");
            Assert.Greater(_instance.transform.position.y, startPos.y + 1.5f);
        }

        [UnityTest]
        public IEnumerator WalkingThroughStairZoneWithoutVerticalInput_NeverEngagesStairs()
        {
            const int triggerLayer = 11;
            var animator = _instance.GetComponent<Animator>();
            var startPos = _instance.transform.position;

            var zoneObject = new GameObject("TestLadderPassThrough") { layer = triggerLayer, tag = "Stairs" };
            var zoneCollider = zoneObject.AddComponent<BoxCollider2D>();
            zoneCollider.isTrigger = true;
            zoneCollider.size = new Vector2(1f, 2.2f);
            zoneObject.transform.position = startPos + new Vector3(0.3f, 1f, 0f);
            var zone = zoneObject.AddComponent<StairZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("_kind").enumValueIndex = (int)StairKind.Ladder;
            so.FindProperty("_bottomLocalOffset").vector2Value = new Vector2(0f, -1f);
            so.FindProperty("_topLocalOffset").vector2Value = new Vector2(0f, 1f);
            so.FindProperty("_climbSpeed").floatValue = 4f;
            so.ApplyModifiedPropertiesWithoutUndo();

            Press(_keyboard.dKey);
            for (var i = 0; i < 60; i++)
            {
                yield return null;
                Assert.IsFalse(animator.GetBool("OnStairs"), "Plain horizontal walking through a StairZone must never hijack movement.");
            }
            Release(_keyboard.dKey);

            Object.Destroy(zoneObject);

            Assert.Greater(_instance.transform.position.x, startPos.x,
                "Should have walked straight through the zone's footprint like normal ground.");
        }

        [UnityTest]
        public IEnumerator PinnedAtTopOfLadder_WalkingSideways_LeavesTheStair()
        {
            const int triggerLayer = 11;
            var animator = _instance.GetComponent<Animator>();
            var startPos = _instance.transform.position;

            var zoneObject = new GameObject("TestLadderSidewaysExit") { layer = triggerLayer, tag = "Stairs" };
            var zoneCollider = zoneObject.AddComponent<BoxCollider2D>();
            zoneCollider.isTrigger = true;
            zoneCollider.size = new Vector2(1f, 2.2f);
            zoneObject.transform.position = startPos + new Vector3(0f, 1f, 0f);
            var zone = zoneObject.AddComponent<StairZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("_kind").enumValueIndex = (int)StairKind.Ladder;
            so.FindProperty("_bottomLocalOffset").vector2Value = new Vector2(0f, -1f);
            so.FindProperty("_topLocalOffset").vector2Value = new Vector2(0f, 1f);
            so.FindProperty("_climbSpeed").floatValue = 4f;
            so.ApplyModifiedPropertiesWithoutUndo();

            Press(_keyboard.wKey);
            // By height, not by a number of frames: in a slow Editor 30 frames took him past the
            // top while still climbing, which (rightly) lets him off, and the test failed.
            for (var i = 0; i < 600 && _instance.transform.position.y < startPos.y + 1.7f; i++)
                yield return null;
            Release(_keyboard.wKey);
            yield return null;

            // Reached the top and let go of Up — without sideways-exit this used to pin the
            // player in stair mode forever, unresponsive to A/D (reported as "fica preso no ar").
            Assert.IsTrue(animator.GetBool("OnStairs"), "Sanity check: should still be at the top of the stair here.");

            Press(_keyboard.dKey);
            for (var i = 0; i < 10; i++)
                yield return null;
            Release(_keyboard.dKey);

            Object.Destroy(zoneObject);

            Assert.IsFalse(animator.GetBool("OnStairs"), "Pushing sideways at the top must free the player from stair mode.");
        }

        [UnityTest]
        public IEnumerator HoldingInteractAndMove_PushesAPushableBox()
        {
            const int environmentLayer = 10;

            var boxObject = new GameObject("TestPushableBox") { layer = environmentLayer };
            boxObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var boxCollider = boxObject.AddComponent<BoxCollider2D>();
            boxCollider.size = new Vector2(0.4f, 0.4f);
            boxObject.transform.position = new Vector3(_instance.transform.position.x + 0.5f, _instance.transform.position.y, 0f);
            var pushable = boxObject.AddComponent<Pushable>();
            var so = new SerializedObject(pushable);
            so.FindProperty("_mass").floatValue = 1f;
            so.FindProperty("_collisionMask").intValue = 1 << environmentLayer;
            so.ApplyModifiedPropertiesWithoutUndo();

            var startBoxX = boxObject.transform.position.x;

            Press(_keyboard.eKey);
            yield return null;
            Press(_keyboard.dKey);
            for (var i = 0; i < 60; i++)
                yield return null;
            Release(_keyboard.dKey);
            Release(_keyboard.eKey);

            var movedBoxX = boxObject.transform.position.x;
            Object.Destroy(boxObject);

            Assert.Greater(movedBoxX, startBoxX);
        }

        [UnityTest]
        public IEnumerator PushingBoxIntoWall_NeverSlidesInsideIt()
        {
            const int environmentLayer = 10;

            var boxObject = new GameObject("TestPushableBoxAgainstWall") { layer = environmentLayer };
            boxObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var boxCollider = boxObject.AddComponent<BoxCollider2D>();
            boxCollider.size = new Vector2(0.4f, 0.4f);
            var boxStartX = _instance.transform.position.x + 0.5f;
            boxObject.transform.position = new Vector3(boxStartX, _instance.transform.position.y, 0f);
            var pushable = boxObject.AddComponent<Pushable>();
            var so = new SerializedObject(pushable);
            so.FindProperty("_mass").floatValue = 1f;
            so.FindProperty("_collisionMask").intValue = 1 << environmentLayer;
            so.ApplyModifiedPropertiesWithoutUndo();

            // A wall just ahead of the box, close enough that pushing reaches it quickly and
            // then keeps bumping against it for the rest of the hold — this is exactly the
            // "already flush, cast again" case that tunnels without a skin-width margin.
            var wallX = boxStartX + 0.3f;
            var wall = new GameObject("TestWallForBox") { layer = environmentLayer };
            var wallCollider = wall.AddComponent<BoxCollider2D>();
            wallCollider.size = new Vector2(0.05f, 1f);
            wall.transform.position = new Vector3(wallX, _instance.transform.position.y, 0f);

            Press(_keyboard.eKey);
            yield return null;
            Press(_keyboard.dKey);
            // Walking at ~2.2 u/s for 3s covers ~6.6 units — the box only needs to travel ~0.1u
            // to reach the wall, so this holds it bumping against the wall for most of the time.
            for (var i = 0; i < 180; i++)
                yield return null;
            Release(_keyboard.dKey);
            Release(_keyboard.eKey);

            var boxRightEdge = boxObject.transform.position.x + boxCollider.size.x / 2f;
            var wallLeftEdge = wall.transform.position.x - wallCollider.size.x / 2f;

            Object.Destroy(boxObject);
            Object.Destroy(wall);

            Assert.LessOrEqual(boxRightEdge, wallLeftEdge + 0.001f,
                "The box must stop flush against the wall, never slide inside it.");
        }

        [UnityTest]
        public IEnumerator HoldingMoveWithoutInteract_DoesNotPushABox()
        {
            const int environmentLayer = 10;

            var boxObject = new GameObject("TestPushableBoxNoInteract") { layer = environmentLayer };
            boxObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var boxCollider = boxObject.AddComponent<BoxCollider2D>();
            boxCollider.size = new Vector2(0.4f, 0.4f);
            boxObject.transform.position = new Vector3(_instance.transform.position.x + 0.5f, _instance.transform.position.y, 0f);
            var pushable = boxObject.AddComponent<Pushable>();
            var so = new SerializedObject(pushable);
            so.FindProperty("_mass").floatValue = 1f;
            so.FindProperty("_collisionMask").intValue = 1 << environmentLayer;
            so.ApplyModifiedPropertiesWithoutUndo();

            var startBoxX = boxObject.transform.position.x;

            Press(_keyboard.dKey);
            for (var i = 0; i < 60; i++)
                yield return null;
            Release(_keyboard.dKey);

            var movedBoxX = boxObject.transform.position.x;
            Object.Destroy(boxObject);

            Assert.AreEqual(startBoxX, movedBoxX, 0.001f, "Without Interact held, the box should just block the player like a wall.");
        }
    }
}
