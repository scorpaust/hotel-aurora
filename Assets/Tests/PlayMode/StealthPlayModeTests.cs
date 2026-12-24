#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    // F3-01 "Testes": an enemy and a hiding spot — hidden behind it he is safe, lit in front of
    // it he is seen, and a gasp next to it gives him away.
    public class StealthPlayModeTests : InputTestFixture
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private static readonly Vector3 Origin = new(500f, 0.78f, 0f);

        private Keyboard _keyboard = null!;
        private TestInputScope? _inputScope;
        private GameObject _tomas = null!;
        private GameObject _spotObject = null!;
        private GameObject _enemyObject = null!;
        private GameObject? _light;
        private HidingSpot _spot = null!;
        private StealthEnemy _enemy = null!;
        private EnemyDefinition _definition = null!;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _inputScope = TestInputScope.Push();
            // Another test may have reset the services: bring what these need.
            if (!Services.TryGet<IGameStateService>(out var state))
            {
                state = new GameStateService();
                Services.Register(state);
            }

            if (!Services.TryGet<NoiseSystem>(out _))
                Services.Register(new NoiseSystem());
            if (state.CurrentState != GameState.Playing)
                state.SetState(GameState.Playing);

            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), Origin, Quaternion.identity);

            _spotObject = new GameObject("TestSpot") { layer = LayerMask.NameToLayer("Trigger") };
            _spotObject.transform.position = Origin + new Vector3(-2.5f, -0.78f, 0f);
            var box = _spotObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            _spot = _spotObject.AddComponent<HidingSpot>();

            _definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            _definition.ConfigureStealth("test_enemy", 1.4f, 1.8f);
            _enemyObject = new GameObject("TestEnemy");
            _enemyObject.transform.position = Origin + new Vector3(0f, -0.78f, 0f);
            _enemy = _enemyObject.AddComponent<StealthEnemy>();
            _enemy.Configure(_definition, new Transform[0], 0, LayerMask.GetMask("Trigger"), null, null);
        }

        public override void TearDown()
        {
            foreach (var go in new[] { _tomas, _spotObject, _enemyObject, _light })
            {
                if (go != null)
                    Object.Destroy(go);
            }

            Object.Destroy(_definition);
            _inputScope?.Dispose();
            base.TearDown();
        }

        private static IEnumerator Wait(float seconds)
        {
            var end = Time.time + seconds;
            while (Time.time < end)
                yield return null;
        }

        private IEnumerator HideBehindTheEnemy()
        {
            // Next to the spot, 2.2 units behind the enemy (which faces right): never in sight, never touching.
            _tomas.transform.position = _spotObject.transform.position + new Vector3(0.3f, 0.78f, 0f);
            yield return null;
            _spot.Interact(new InteractionContext(_tomas));
            yield return Wait(0.6f); // getting in takes 0.4 s
            Assert.IsTrue(_spot.IsFullyInside);
        }

        [UnityTest]
        public IEnumerator WithRealKeys_TheTapThatGetsHimInDoesNotGetHimOut_AndATapGetsHimOut()
        {
            // The spot just in front of Tomás, where PlayerInteractor looks; the enemy far away.
            _enemyObject.transform.position = Origin + new Vector3(20f, -0.78f, 0f);
            _tomas.transform.position = _spotObject.transform.position + new Vector3(-0.4f, 0.78f, 0f);
            yield return Wait(0.3f); // PlayerInteractor re-targets at 10 Hz

            Press(_keyboard.eKey);
            yield return null;
            yield return Wait(0.08f);
            Release(_keyboard.eKey);
            yield return Wait(0.6f);
            Assert.IsTrue(_spot.IsFullyInside, "a normal tap gets him in and he stays in");

            Press(_keyboard.eKey);
            yield return Wait(0.08f);
            Release(_keyboard.eKey);
            yield return null;
            yield return null;
            Assert.IsFalse(_spot.IsOccupied, "a tap inside gets him out");
        }

        [UnityTest]
        public IEnumerator WarpedWhileHidden_HeIsOut_AndAtTheNewPlace()
        {
            yield return HideBehindTheEnemy();
            var player = _tomas.GetComponent<PlayerController>();
            var target = (Vector2)Origin + new Vector2(8f, 0f);

            player.WarpTo(target); // what "back to the last checkpoint" does

            Assert.IsFalse(player.IsHidden);
            Assert.IsFalse(_spot.IsOccupied);
            Assert.AreEqual(target.x, player.transform.position.x, 0.01f);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.AreEqual(target.x, player.transform.position.x, 0.1f, "he must not be pulled back to the wardrobe");
            Assert.IsTrue(_tomas.GetComponentInChildren<SpriteRenderer>().enabled);
        }

        [UnityTest]
        public IEnumerator HiddenBehindIt_IsNotNoticed()
        {
            yield return HideBehindTheEnemy();
            yield return Wait(3f);

            Assert.AreEqual(AwarenessState.Idle, _enemy.State);
        }

        [UnityTest]
        public IEnumerator StandingLitInFrontOfIt_IsSeen()
        {
            _tomas.transform.position = Origin + new Vector3(3f, 0f, 0f);
            _light = new GameObject("TestLight");
            _light.transform.position = _tomas.transform.position;
            var lit = _light.AddComponent<BoxCollider2D>();
            lit.isTrigger = true;
            lit.size = new Vector2(3f, 4f);
            _light.AddComponent<LitZone>();

            var end = Time.time + 3f;
            while (_enemy.State != AwarenessState.Alert && Time.time < end)
                yield return null;

            Assert.AreEqual(AwarenessState.Alert, _enemy.State);
        }

        [UnityTest]
        public IEnumerator LettingTheBreathGoWithItAlongside_GivesHimAway()
        {
            yield return HideBehindTheEnemy();
            _enemyObject.transform.position = _spotObject.transform.position + new Vector3(1f, 0f, 0f);

            Press(_keyboard.eKey);
            yield return Wait(0.5f);
            Assert.IsTrue(_spot.IsHoldingBreath);
            Release(_keyboard.eKey);
            yield return null;
            yield return null;

            Assert.AreEqual(AwarenessState.Alert, _enemy.State);
            Assert.IsTrue(_spot.IsOccupied, "a long press is the breath, not getting out");
        }
    }
}
