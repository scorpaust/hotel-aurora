#nullable enable

using System.Collections;
using Aurora.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;

using Is = UnityEngine.TestTools.Constraints.Is;

namespace Aurora.Tests.PlayMode
{
    public class AudioDirectorPlayModeTests
    {
        private GameObject _go = null!;
        private FadingVoices _voices = null!;
        private AudioClip _room = null!;
        private AudioClip _chase = null!;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Voices", typeof(AudioListener));
            _voices = new FadingVoices(new[] { _go.AddComponent<AudioSource>(), _go.AddComponent<AudioSource>(), _go.AddComponent<AudioSource>() });
            _room = AudioClip.Create("room", 44100 * 20, 1, 44100, false);
            _chase = AudioClip.Create("chase", 44100 * 20, 1, 44100, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_go);
            Object.Destroy(_room);
            Object.Destroy(_chase);
        }

        [UnityTest]
        public IEnumerator Crossfade_NeverLeavesAHole()
        {
            _voices.Play(_room, 1f, 0.1f);
            _voices.Tick(0.2f);
            Assert.AreEqual(1f, _voices.VolumeOf(_room), 0.001f);
            yield return null;

            _voices.Play(_chase, 1f, 1f);
            for (var i = 0; i < 10; i++)
            {
                _voices.Tick(0.1f);
                Assert.Greater(_voices.VolumeOf(_room) + _voices.VolumeOf(_chase), 0.95f, $"step {i}");
            }

            _voices.Tick(0.1f);
            Assert.AreEqual(0f, _voices.VolumeOf(_room));
            Assert.AreEqual(1f, _voices.VolumeOf(_chase), 0.001f);
        }

        [UnityTest]
        public IEnumerator TheRoomsTheme_GoesOnWhereItWas()
        {
            var source = _go.GetComponents<AudioSource>()[0];
            _voices.Play(_room, 1f, 0.1f);
            _voices.Tick(0.2f);
            source.time = 5f;
            yield return null;

            _voices.Play(_chase, 1f, 0.1f);
            _voices.Tick(0.2f);
            _voices.Tick(0.2f);
            Assert.IsFalse(source.isPlaying);

            _voices.Play(_room, 1f, 0.1f);
            Assert.GreaterOrEqual(source.time, 4.9f);
        }

        [Test]
        public void Ticking_AllocatesNothing()
        {
            _voices.Play(_room, 1f, 1f);
            Assert.That(() => _voices.Tick(0.01f), Is.Not.AllocatingGCMemory());
        }
    }
}
