#nullable enable

using System.Linq;
using Aurora.Core;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    // F3-02 "Testes / EditMode: cálculo do elástico" — plus the hotel's line rules.
    public class ChaseTests
    {
        private readonly ChaseSettings _s = new();

        private float Speed(float distance, bool onScreen = true, bool busy = false, bool tolerant = false) =>
            ChaseElastic.TargetSpeed(_s, distance, onScreen, busy, tolerant);

        [Test]
        public void Close_EasesOffToTheNearMissSpeed()
        {
            Assert.AreEqual(_s.NearSpeed, Speed(1f), 1e-4f);
            Assert.AreEqual(_s.NearSpeed, Speed(_s.NearDistance), 1e-4f);
        }

        [Test]
        public void InTheBand_RampsFromNearToBase()
        {
            var middle = Speed((_s.NearDistance + _s.FarDistance) / 2f);
            Assert.Greater(middle, _s.NearSpeed);
            Assert.Less(middle, _s.BaseSpeed);
            Assert.AreEqual(_s.BaseSpeed, Speed(_s.FarDistance), 1e-4f);
        }

        [Test]
        public void AlwaysSlowerThanTomasRunning_WhileOnScreen()
        {
            for (var d = 0f; d < 20f; d += 0.5f)
                Assert.Less(Speed(d, onScreen: true), 4.5f, $"at {d} u");
        }

        [Test]
        public void Far_CatchesUpOnlyOffScreen_AndNeverPastTopSpeed()
        {
            Assert.AreEqual(_s.BaseSpeed, Speed(8f, onScreen: true), 1e-4f);
            Assert.Greater(Speed(6f, onScreen: false), _s.BaseSpeed);
            Assert.AreEqual(_s.CatchUpSpeed, Speed(30f, onScreen: false), 1e-4f);
        }

        [Test]
        public void TomasBusyWithATool_ChaserSlowsRight_Down()
        {
            Assert.AreEqual(_s.MechanismSpeed, Speed(1f, busy: true), 1e-4f);
            Assert.AreEqual(_s.MechanismSpeed, Speed(20f, onScreen: false, busy: true), 1e-4f);
        }

        [Test]
        public void Tolerant_Is15PercentSlower_AndMoreGenerous()
        {
            for (var d = 0.5f; d < 12f; d += 0.5f)
                Assert.AreEqual(Speed(d) * 0.85f, Speed(d, tolerant: true), 0.35f, $"at {d} u");
            Assert.AreEqual(_s.BaseSpeed * 0.85f, Speed(20f, tolerant: true), 1e-4f);
            // Eases off sooner and catches later.
            Assert.AreEqual(_s.NearSpeed * 0.85f, Speed(_s.NearDistance + 0.9f, tolerant: true), 1e-4f);
            Assert.IsTrue(ChaseElastic.IsCaught(_s, 0.55f, false));
            Assert.IsFalse(ChaseElastic.IsCaught(_s, 0.55f, true));
            Assert.Greater(ChaseElastic.ObstacleDelay(_s, 3f, true), 3f);
        }

        [Test]
        public void Step_AcceleratesGradually()
        {
            var speed = ChaseElastic.Step(_s, 0f, 4f, 0.1f);
            Assert.AreEqual(_s.Acceleration * 0.1f, speed, 1e-4f);
            Assert.AreEqual(4f, ChaseElastic.Step(_s, 3.9f, 4f, 1f), 1e-4f);
        }

        [Test]
        public void Caught_WithinTheCatchDistanceOnly()
        {
            Assert.IsTrue(ChaseElastic.IsCaught(_s, _s.CatchDistance, false));
            Assert.IsFalse(ChaseElastic.IsCaught(_s, _s.CatchDistance + 0.01f, false));
        }

        private static readonly string[] Keys = Enumerable.Range(1, 12).Select(i => $"hotel.caught.{i:00}").ToArray();

        [Test]
        public void CaughtLines_FirstIsAlwaysTheFirst_ThenNeverTheSameTwiceInARow()
        {
            Assert.AreEqual("hotel.caught.01", CaughtLines.Pick(Keys, 1, _ => true));
            var previous = CaughtLines.Pick(Keys, 1, _ => true);
            for (var n = 2; n < 40; n++)
            {
                var line = CaughtLines.Pick(Keys, n, _ => true);
                Assert.AreNotEqual(previous, line, $"catch {n}");
                Assert.AreEqual(line, CaughtLines.Pick(Keys, n, _ => true), "deterministic");
                previous = line;
            }
        }

        [Test]
        public void CaughtLines_ALockedLineNeverShows()
        {
            for (var n = 1; n < 40; n++)
                Assert.AreNotEqual("hotel.caught.10", CaughtLines.Pick(Keys, n, k => k != "hotel.caught.10"));
            Assert.IsTrue(Enumerable.Range(2, 11).Any(n => CaughtLines.Pick(Keys, n, _ => true) == "hotel.caught.10"));
        }
    }
}
