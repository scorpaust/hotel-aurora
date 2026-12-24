#nullable enable

using Aurora.Audio;
using Aurora.Core;
using Aurora.Narrative;
using NUnit.Framework;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    // F4-04: where a cutscene may start from and go back to, the hold to skip, and once per save.
    public class CutsceneTests
    {
        [Test]
        public void Cutscene_StartsFromPlaying_AndGoesBackToIt()
        {
            var state = new GameStateService();
            state.SetState(GameState.Playing);
            state.SetState(GameState.Cutscene);
            Assert.AreEqual(GameState.Cutscene, state.CurrentState);
            state.SetState(GameState.Playing);
            Assert.AreEqual(GameState.Playing, state.CurrentState);
        }

        [Test]
        public void Skip_NeedsTheWholeHold()
        {
            var skip = new HoldToSkip();
            skip.Tick(false, 0.1f);
            Assert.IsFalse(skip.Tick(true, 0.6f));
            Assert.AreEqual(0.6f, skip.Progress, 0.001f);
            Assert.IsFalse(skip.Tick(false, 0.1f), "letting go starts over");
            Assert.AreEqual(0f, skip.Progress);
            Assert.IsFalse(skip.Tick(true, 0.6f));
            Assert.IsTrue(skip.Tick(true, 0.5f));
        }

        [Test]
        public void Skip_IgnoresAButtonAlreadyDownWhenTheSceneStarts()
        {
            var skip = new HoldToSkip();
            Assert.IsFalse(skip.Tick(true, 5f));
            Assert.AreEqual(0f, skip.Progress);
            skip.Tick(false, 0.1f);
            Assert.IsTrue(skip.Tick(true, HoldToSkip.Seconds));
        }

        [Test]
        public void PlaysOnce_IsSpentByItsFlag()
        {
            var definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            var flags = new WorldFlagsService();
            definition.Configure("teste", null, playsOnce: true);
            Assert.IsFalse(definition.IsSpent(flags));
            flags.SetFlag(definition.SeenFlag, 1);
            Assert.IsTrue(definition.IsSpent(flags));
            definition.Configure("teste", null, playsOnce: false);
            Assert.IsFalse(definition.IsSpent(flags));
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void Music_IsSilentInACutscene_ExceptInAConfrontation()
        {
            Assert.AreEqual(MusicTrack.None, MusicSelector.Next(MusicTrack.Room, GameState.Cutscene, false, false, false));
            Assert.AreEqual(MusicTrack.Boss, MusicSelector.Next(MusicTrack.Boss, GameState.Cutscene, false, false, true));
        }
    }
}
