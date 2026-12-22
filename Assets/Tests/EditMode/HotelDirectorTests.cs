#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using Aurora.Gameplay;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    // F3-03 "Testes / EditMode: elegibilidade e cooldowns do diretor", plus the 10-minute run.
    public class HotelDirectorTests
    {
        private static readonly HotelEventKind[] RoomKinds =
        {
            HotelEventKind.Bell, HotelEventKind.Voices, HotelEventKind.Mirror,
            HotelEventKind.ChangingCorridor, HotelEventKind.FoldingStair, HotelEventKind.FearfulLift
        };

        private static List<HotelEventTuning> Tunings()
        {
            var list = new List<HotelEventTuning>();
            foreach (var kind in RoomKinds)
                list.Add(HotelEventTuning.DefaultFor(kind));
            return list;
        }

        private static HotelDirectorInput Playing() => new() { CanFire = true, BubblesQuiet = true };

        [Test]
        public void Tension_RisesWithTime_AndNothingHappensBelowTheThreshold()
        {
            var logic = new HotelDirectorLogic();
            var input = Playing();
            logic.Tick(10f, input);
            Assert.AreEqual(0.06f, logic.Tension, 1e-4f);
            Assert.AreEqual(-1, logic.Pick(RoomKinds, Tunings(), input));
        }

        [Test]
        public void Noise_IsCappedPerWindow()
        {
            var logic = new HotelDirectorLogic();
            for (var i = 0; i < 10; i++)
                logic.Noise(HotelDirectorLogic.NoiseAmount(NoiseKind.Loud));
            Assert.AreEqual(HotelDirectorLogic.NoiseWindowCap, logic.Tension, 1e-4f, "running can't buy a burst of events");
        }

        [Test]
        public void OutsidePlaying_TimeGoesOn_ButTensionHolds_AndNothingFires()
        {
            var logic = new HotelDirectorLogic();
            logic.SetTension(0.9f);
            var dialogue = new HotelDirectorInput { CanFire = false, BubblesQuiet = true };
            logic.Tick(30f, dialogue);
            Assert.AreEqual(0.9f, logic.Tension, 1e-4f);
            Assert.AreEqual(-1, logic.Pick(RoomKinds, Tunings(), dialogue));
        }

        [Test]
        public void Picked_TheLongestOverdue_NeverTheSameKindTwice_AndCooldownsHold()
        {
            var logic = new HotelDirectorLogic();
            var tunings = Tunings();
            var input = Playing();
            logic.SetTension(1f);
            var first = logic.Pick(RoomKinds, tunings, input);
            Assert.AreEqual(0, first, "never fired = most overdue; ties by list order");
            logic.Record(RoomKinds[first], tunings[first]);

            logic.SetTension(1f);
            Assert.AreEqual(-1, logic.Pick(RoomKinds, tunings, input), "global cooldown");
            logic.Tick(HotelDirectorLogic.AmbientGlobalCooldown + 0.1f, input);
            logic.SetTension(1f);
            var second = logic.Pick(RoomKinds, tunings, input);
            Assert.AreNotEqual(first, second);
        }

        [Test]
        public void Danger_IsBlocked_WhenHiddenOrBusy_AmbientIsNot()
        {
            var logic = new HotelDirectorLogic();
            logic.SetTension(1f);
            var blocked = new HotelDirectorInput { CanFire = true, BubblesQuiet = true, DangerBlocked = true };
            Assert.IsFalse(logic.IsEligible(HotelEventKind.FoldingStair, HotelEventTuning.DefaultFor(HotelEventKind.FoldingStair), blocked));
            Assert.IsTrue(logic.IsEligible(HotelEventKind.Bell, HotelEventTuning.DefaultFor(HotelEventKind.Bell), blocked));
        }

        [Test]
        public void Sounds_WaitForBeatrizBubbles()
        {
            var logic = new HotelDirectorLogic();
            logic.SetTension(1f);
            var talking = new HotelDirectorInput { CanFire = true, BubblesQuiet = false };
            Assert.IsFalse(logic.IsEligible(HotelEventKind.Voices, HotelEventTuning.DefaultFor(HotelEventKind.Voices), talking));
        }

        [Test]
        public void RoomChange_AndLoads_GiveAQuietMoment()
        {
            var logic = new HotelDirectorLogic();
            logic.SetTension(1f);
            logic.EnteredRoom(false);
            Assert.AreEqual(0.8f, logic.Tension, 1e-4f);
            Assert.AreEqual(-1, logic.Pick(RoomKinds, Tunings(), Playing()), "first 8 s of a room");
            logic.Loaded();
            Assert.AreEqual(HotelDirectorLogic.AfterLoadTension, logic.Tension, 1e-4f);
        }

        [Test]
        public void CalmRoom_NeverPassesThePointThree()
        {
            var logic = new HotelDirectorLogic();
            var calm = new HotelDirectorInput { CanFire = true, BubblesQuiet = true, CalmRoom = true };
            logic.Tick(600f, calm);
            Assert.LessOrEqual(logic.Tension, HotelDirectorLogic.CalmCap + 1e-4f);
        }

        // F3-03 criterion: 10 minutes with the director on — no kind twice in a row, nothing during dialogue.
        [Test]
        public void TenMinutes_NoKindTwiceInARow_NothingInDialogue_AndPaced()
        {
            var logic = new HotelDirectorLogic();
            var tunings = Tunings();
            var fired = new List<HotelEventKind>();
            var dangerous = 0;
            const float dt = 1f / 30f;
            for (var t = 0f; t < 600f; t += dt)
            {
                var second = (int)t;
                // A conversation from 120 to 150 s and from 400 to 420 s; running noise now and then.
                var inDialogue = second is >= 120 and < 150 or >= 400 and < 420;
                var input = new HotelDirectorInput
                {
                    CanFire = !inDialogue,
                    BubblesQuiet = true,
                    Hidden = second % 97 < 10,
                    DangerBlocked = second % 97 < 10
                };
                if (second % 13 == 0 && t - second < dt) // one loud step now and then
                    logic.Noise(HotelDirectorLogic.NoiseAmount(NoiseKind.Loud));
                if (second % 150 == 0 && t - second < dt)
                    logic.EnteredRoom(second % 300 == 0);

                logic.Tick(dt, input);
                var pick = logic.Pick(RoomKinds, tunings, input);
                if (pick < 0)
                    continue;
                Assert.IsFalse(inDialogue, $"nothing during dialogue (at {t:0} s)");
                if (fired.Count > 0)
                    Assert.AreNotEqual(fired[^1], RoomKinds[pick], $"no kind twice in a row (at {t:0} s)");
                fired.Add(RoomKinds[pick]);
                if (tunings[pick].Dangerous)
                    dangerous++;
                logic.Record(RoomKinds[pick], tunings[pick]);
            }

            Assert.That(fired.Count, Is.InRange(8, 12), $"paced: {fired.Count} events in 10 min");
            Assert.That(dangerous, Is.InRange(1, 3), "the tension builds up to danger, a few times at most");
        }

        [Test]
        public void FatherSignature_ShortShortLong_NeverFasterThanThreeHertz()
        {
            Assert.IsTrue(ElectricalHint.IsOn(0.1f));
            Assert.IsFalse(ElectricalHint.IsOn(0.3f));
            Assert.IsTrue(ElectricalHint.IsOn(0.5f));
            Assert.IsFalse(ElectricalHint.IsOn(0.7f));
            Assert.IsTrue(ElectricalHint.IsOn(1.2f), "the long one");
            Assert.IsFalse(ElectricalHint.IsOn(2.0f), "the pause");

            // Count rising edges per second over many cycles: ≤ 3 Hz.
            var edges = 0;
            var was = false;
            for (var t = 0f; t < 28f; t += 0.01f)
            {
                var on = ElectricalHint.IsOn(t);
                if (on && !was)
                    edges++;
                was = on;
            }

            Assert.LessOrEqual(edges / 28f, 3f);
        }
    }
}
