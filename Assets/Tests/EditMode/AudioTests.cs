#nullable enable

using Aurora.Audio;
using Aurora.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Aurora.Tests.EditMode
{
    public class AudioTests
    {
        [TestCase(1f, 0f)]
        [TestCase(0.5f, -12.04f)]
        [TestCase(0.1f, -40f)]
        [TestCase(0f, AudioLevels.SilenceDb)]
        public void Slider_BecomesDecibels(float slider, float decibels) =>
            Assert.AreEqual(decibels, AudioLevels.ToDecibels(slider), 0.01f);

        [Test]
        public void Decibels_AndBack_GiveTheSameSlider()
        {
            for (var slider = 0.05f; slider <= 1f; slider += 0.05f)
                Assert.AreEqual(slider, AudioLevels.FromDecibels(AudioLevels.ToDecibels(slider)), 0.001f);
            Assert.AreEqual(0f, AudioLevels.FromDecibels(AudioLevels.SilenceDb));
        }

        private static MusicTrack Next(MusicTrack current, GameState state, bool menu = false, bool memory = false, bool boss = false) =>
            MusicSelector.Next(current, state, menu, memory, boss);

        [Test]
        public void ADoorOrAPauseInAChase_KeepsItsMusic()
        {
            var track = Next(MusicTrack.Room, GameState.Chase);
            Assert.AreEqual(MusicTrack.Chase, track);
            Assert.AreEqual(MusicTrack.Chase, Next(track, GameState.Transition));
            Assert.AreEqual(MusicTrack.Chase, Next(track, GameState.Paused));
            Assert.AreEqual(MusicTrack.Room, Next(track, GameState.Playing));
        }

        [Test]
        public void BeingCaught_IsSilent() => Assert.AreEqual(MusicTrack.None, Next(MusicTrack.Chase, GameState.GameOver, boss: true));

        [Test]
        public void ABoss_BeatsAChaseAndAMemory()
        {
            Assert.AreEqual(MusicTrack.Boss, Next(MusicTrack.Room, GameState.Chase, boss: true));
            Assert.AreEqual(MusicTrack.Boss, Next(MusicTrack.Memory, GameState.Playing, memory: true, boss: true));
        }

        [Test]
        public void TheMenu_IsSilentUntilTheSplashIsPassed()
        {
            Assert.AreEqual(MusicTrack.None, Next(MusicTrack.None, GameState.MainMenu));
            Assert.AreEqual(MusicTrack.Menu, Next(MusicTrack.None, GameState.MainMenu, menu: true));
        }

        [Test]
        public void TensionLayer_RisesWithTheTension_AndOnlyOverTheRoomsMusic()
        {
            Assert.AreEqual(0f, MusicSelector.TensionLayer(MusicTrack.Room, 0.2f));
            Assert.Greater(MusicSelector.TensionLayer(MusicTrack.Room, 0.6f), MusicSelector.TensionLayer(MusicTrack.Room, 0.4f));
            Assert.AreEqual(1f, MusicSelector.TensionLayer(MusicTrack.Room, 1f));
            Assert.AreEqual(0f, MusicSelector.TensionLayer(MusicTrack.Chase, 1f));
        }

        [Test]
        public void Hiding_MufflesEvenWithoutFilters_ButKeepsTheEffectsAudible()
        {
            var hidden = AudioMood.For(GameState.Playing, hidden: true, inMemory: false);
            Assert.Less(hidden.MusicDb, -6f);
            Assert.Less(hidden.AmbienceDb, -6f);
            Assert.GreaterOrEqual(hidden.SfxDb, -3f);
            Assert.Less(hidden.WorldCutoff, AudioMood.OpenCutoff);
            Assert.AreEqual(AudioMood.Normal, AudioMood.For(GameState.Playing, false, false));
        }

        [Test]
        public void Mood_Lerp_StartsAndEndsExactly()
        {
            Assert.AreEqual(AudioMood.Normal.WorldCutoff, AudioMood.Lerp(AudioMood.Normal, AudioMood.Hiding, 0f).WorldCutoff, 0.5f);
            Assert.AreEqual(AudioMood.Hiding.WorldCutoff, AudioMood.Lerp(AudioMood.Normal, AudioMood.Hiding, 1f).WorldCutoff, 0.5f);
        }

        [Test]
        public void TheMixer_ExposesEveryParameter()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Audio/AuroraMixer.mixer");
            foreach (var parameter in new[]
                     {
                         MixerParameters.Music, MixerParameters.Sfx, MixerParameters.Ambience, MixerParameters.Ui,
                         MixerParameters.MusicCutoff, MixerParameters.WorldCutoff, MixerParameters.WorldReverb
                     })
                Assert.IsTrue(mixer.GetFloat(parameter, out _), parameter);
        }
    }
}
