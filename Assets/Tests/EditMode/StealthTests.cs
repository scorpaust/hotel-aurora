using Aurora.Core;
using NUnit.Framework;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    // F3-01 "Testes": perception states with simulated stimuli, plus breath, visibility and noise.
    public class StealthTests
    {
        private const float Step = 0.05f;
        private static readonly Vector2 Player = new(3f, 0f);

        private static Perception NewPerception() => new(new PerceptionSettings());

        private static void Run(Perception perception, float seconds, float visibility)
        {
            for (var t = 0f; t < seconds; t += Step)
                perception.Tick(Step, visibility, Player);
        }

        [Test]
        public void HiddenOrCrouchedInTheDark_IsNeverNoticed()
        {
            var perception = NewPerception();
            var crouchedInDark = StealthVisibility.Of(false, true, false, false, false);
            var hidden = StealthVisibility.Of(true, false, true, false, true);

            Run(perception, 10f, crouchedInDark);
            Run(perception, 10f, hidden);

            Assert.AreEqual(0f, crouchedInDark);
            Assert.AreEqual(0f, hidden);
            Assert.AreEqual(AwarenessState.Idle, perception.State);
        }

        [Test]
        public void StandingInTheDark_BuildsUpThroughEveryState()
        {
            var perception = NewPerception();
            var visibility = StealthVisibility.Of(false, false, false, false, false) * StealthVisibility.DistanceFactor(3f, 5f);

            Run(perception, 1.2f, visibility);
            Assert.AreEqual(AwarenessState.Suspicious, perception.State, "about 0.9 s");
            Run(perception, 1f, visibility);
            Assert.AreEqual(AwarenessState.Searching, perception.State, "about 1.8 s");
            Run(perception, 1.5f, visibility);
            Assert.AreEqual(AwarenessState.Alert, perception.State, "about 3 s");
        }

        [Test]
        public void LanternInSight_IsAlertFast_ButNeverWithoutAMomentOfSuspicion()
        {
            var perception = NewPerception();
            var lantern = StealthVisibility.Of(false, true, false, false, true) * StealthVisibility.DistanceFactor(3f, 5f);
            var sawSuspicion = false;
            var seconds = 0f;

            while (perception.State != AwarenessState.Alert && seconds < 2f)
            {
                perception.Tick(Step, lantern, Player);
                seconds += Step;
                sawSuspicion |= perception.State is AwarenessState.Suspicious or AwarenessState.Searching;
            }

            Assert.AreEqual(AwarenessState.Alert, perception.State);
            Assert.Less(seconds, 0.8f);
            Assert.IsTrue(sawSuspicion, "a readable moment before Alert");
        }

        [Test]
        public void RunningNearby_SendsItSearching_AndNoNoiseEverMakesItAlert()
        {
            var perception = NewPerception();
            perception.Hear(new Noise(Player, 5f, NoiseKind.Loud), 3f);
            Assert.AreEqual(AwarenessState.Searching, perception.State);
            Assert.AreEqual(Player, perception.LastKnownPosition);

            for (var i = 0; i < 20; i++)
                perception.Hear(new Noise(Player, 8f, NoiseKind.Loud), 1f);
            Assert.AreEqual(AwarenessState.Searching, perception.State);
        }

        [Test]
        public void QuietSteps_OnlyMakeItSuspicious()
        {
            var perception = NewPerception();
            for (var i = 0; i < 10; i++)
                perception.Hear(new Noise(Player, 2f, NoiseKind.Quiet), 1.5f);

            Assert.AreEqual(AwarenessState.Suspicious, perception.State);
        }

        [Test]
        public void AGaspClose_IsAlert_AndFarOnlySearching()
        {
            var near = NewPerception();
            near.Hear(new Noise(Player, 4f, NoiseKind.Gasp), 1f);
            Assert.AreEqual(AwarenessState.Alert, near.State);

            var far = NewPerception();
            far.Hear(new Noise(Player, 4f, NoiseKind.Gasp), 3f);
            Assert.AreEqual(AwarenessState.Searching, far.State);
        }

        [Test]
        public void EveryState_StepsDownToIdleOnItsOwn()
        {
            var perception = NewPerception();
            perception.Discover(Player);
            Assert.AreEqual(AwarenessState.Alert, perception.State);

            Run(perception, 3.1f, 0f);
            Assert.AreEqual(AwarenessState.Searching, perception.State);
            Run(perception, 10.1f, 0f);
            Assert.AreEqual(AwarenessState.Suspicious, perception.State);
            Run(perception, 4f, 0f);
            Assert.AreEqual(AwarenessState.Idle, perception.State);
        }

        [Test]
        public void Breath_LettingGoWithTheEnemyNear_IsAGasp()
        {
            var breath = new BreathHold();
            Assert.AreEqual(BreathResult.Started, breath.Tick(0.1f, true, 1f));
            Assert.AreEqual(BreathResult.None, breath.Tick(1f, true, 1f));
            Assert.AreEqual(BreathResult.Gasp, breath.Tick(0.1f, false, 1f));
        }

        [Test]
        public void Breath_LettingGoAfterTheEnemyLeft_IsSafe_AndNeedsAMomentBeforeHoldingAgain()
        {
            var breath = new BreathHold();
            breath.Tick(0.1f, true, 1f);
            Assert.AreEqual(BreathResult.ReleasedSafely, breath.Tick(0.1f, false, 2f));
            Assert.AreEqual(BreathResult.None, breath.Tick(0.1f, true, 1f), "still recovering");
            Assert.AreEqual(BreathResult.Started, breath.Tick(1.5f, true, 1f));
        }

        [Test]
        public void Breath_RunsOutAtFourSeconds()
        {
            var breath = new BreathHold();
            breath.Tick(0.1f, true, 1f);
            var result = BreathResult.None;
            for (var t = 0f; t < 4.2f && result == BreathResult.None; t += Step)
                result = breath.Tick(Step, true, 1f);

            Assert.AreEqual(BreathResult.Gasp, result);
        }

        [Test]
        public void Breath_CannotBeHeldWithNobodyAround()
        {
            Assert.AreEqual(BreathResult.None, new BreathHold().Tick(0.1f, true, 10f));
        }

        [Test]
        public void PerceptionPaths_AllocateNothing()
        {
            var perception = NewPerception();
            var breath = new BreathHold();
            var system = new NoiseSystem();
            var listener = new Listener { ListeningPosition = Vector2.one };
            system.Register(listener);
            var noise = new Noise(Vector2.zero, 5f, NoiseKind.Quiet);

            void Frame(int i)
            {
                var visibility = StealthVisibility.Of(false, i % 2 == 0, i % 3 == 0, false, false) * StealthVisibility.DistanceFactor(3f, 5f);
                perception.Tick(Step, visibility, Player);
                perception.Hear(noise, 2f);
                system.Emit(noise);
                system.NearestListenerDistance(Vector2.zero);
                breath.Tick(Step, i % 5 != 0, 1f);
            }

            for (var i = 0; i < 100; i++)
                Frame(i); // warm up (JIT)
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 10000; i++)
                Frame(i);
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before, "bytes allocated in 10 000 frames");
        }

        private sealed class Listener : INoiseListener
        {
            public Vector2 ListeningPosition { get; set; }
            public int Heard;
            public void Hear(in Noise noise) => Heard++;
        }

        [Test]
        public void Noise_ReachesOnlyListenersWithinItsRadius()
        {
            var system = new NoiseSystem();
            var near = new Listener { ListeningPosition = new Vector2(1f, 0f) };
            var far = new Listener { ListeningPosition = new Vector2(9f, 0f) };
            system.Register(near);
            system.Register(far);

            system.Emit(new Noise(Vector2.zero, 2f, NoiseKind.Quiet));

            Assert.AreEqual(1, near.Heard);
            Assert.AreEqual(0, far.Heard);
            Assert.AreEqual(1f, system.NearestListenerDistance(Vector2.zero), 0.001f);
        }
    }
}
