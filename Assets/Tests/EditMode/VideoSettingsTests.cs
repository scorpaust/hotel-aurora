#nullable enable

using System.IO;
using Aurora.Core;
using Aurora.Persistence;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SettingsService = Aurora.Persistence.SettingsService;

namespace Aurora.Tests.EditMode
{
    public sealed class VideoSettingsTests
    {
        private static readonly Vector2Int Display = new(1920, 1080);
        private static readonly Vector2Int[] Supported =
        {
            new(640, 480), new(1920, 1080), new(1280, 720), new(1920, 1080), new(1600, 900), new(2560, 1440)
        };

        private string _folder = null!;

        [SetUp]
        public void SetUp() => _folder = Path.Combine(Path.GetTempPath(), "aurora-video-" + System.Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, true);
        }

        [Test]
        public void VideoSettings_SurviveTheFile_AndAnOldFileGetsTheDefaults()
        {
            var store = new SaveSlotStore(new FileSaveStorage(_folder));
            store.SaveSettings(new SettingsData
            {
                ScreenWidth = 1280, ScreenHeight = 720, VSync = false, FrameLimit = 60, Brightness = 1.2f, FilmGrain = false
            });
            ISettingsService read = new SettingsService(new SaveSlotStore(new FileSaveStorage(_folder)));
            Assert.AreEqual(new Vector2Int(1280, 720), read.ScreenSize);
            Assert.IsFalse(read.VSync);
            Assert.AreEqual(60, read.FrameLimit);
            Assert.AreEqual(1.2f, read.Brightness, 0.001f);
            Assert.IsFalse(read.FilmGrain);

            File.WriteAllText(Path.Combine(_folder, "settings.json"), "{\"SettingsVersion\":1,\"MasterVolume\":0.5}");
            ISettingsService old = new SettingsService(new SaveSlotStore(new FileSaveStorage(_folder)));
            Assert.AreEqual(0.5f, old.MasterVolume, 0.001f, "the old file was read");
            Assert.AreEqual(ScreenSizes.Automatic, old.ScreenSize);
            Assert.IsTrue(old.VSync);
            Assert.AreEqual(1f, old.Brightness);
            Assert.IsTrue(old.FilmGrain);
        }

        [Test]
        public void ImpossibleValuesInTheFile_AreBroughtBack()
        {
            var store = new SaveSlotStore(new FileSaveStorage(_folder));
            store.SaveSettings(new SettingsData { FrameLimit = 1, Brightness = 40f });
            ISettingsService read = new SettingsService(store);
            Assert.AreEqual(0, read.FrameLimit);
            Assert.AreEqual(SettingsRange.MaxBrightness, read.Brightness);
        }

        [Test]
        public void Sizes_AreSortedOnce_AndAWindowIsSmallerThanTheScreen()
        {
            CollectionAssert.AreEqual(new[] { ScreenSizes.Automatic, new(1280, 720), new(1600, 900), new(1920, 1080) },
                ScreenSizes.Choices(Supported, Display, true));
            CollectionAssert.AreEqual(new[] { ScreenSizes.Automatic, new(1280, 720), new(1600, 900) },
                ScreenSizes.Choices(Supported, Display, false));
        }

        [Test]
        public void ASizeThatIsGone_GoesBackToAutomatic()
        {
            var choices = ScreenSizes.Choices(Supported, Display, true);
            Assert.AreEqual(ScreenSizes.Automatic, ScreenSizes.Usable(new Vector2Int(2560, 1440), choices));
            Assert.AreEqual(new Vector2Int(1600, 900), ScreenSizes.Usable(new Vector2Int(1600, 900), choices));
            Assert.AreEqual(Display, ScreenSizes.InPixels(ScreenSizes.Automatic, Display, true));
            Assert.AreEqual(new Vector2Int(1440, 810), ScreenSizes.InPixels(ScreenSizes.Automatic, Display, false));
        }

        [TestCase(true, 60, false, 1, -1)]
        [TestCase(false, 60, false, 0, 60)]
        [TestCase(false, 0, false, 0, -1)]
        [TestCase(true, 30, true, 0, 30)]
        [TestCase(false, 0, true, 1, -1)]
        public void Pacing(bool vSync, int limit, bool web, int expectedVSync, int expectedRate)
        {
            var pacing = FramePacing.For(vSync, limit, web);
            Assert.AreEqual(expectedVSync, pacing.VSyncCount);
            Assert.AreEqual(expectedRate, pacing.TargetFrameRate);
        }

        [Test]
        public void FrameLimits_GoRound()
        {
            Assert.AreEqual(30, FramePacing.NextLimit(0, 1, false));
            Assert.AreEqual(120, FramePacing.NextLimit(0, -1, false));
            Assert.AreEqual(0, FramePacing.NextLimit(30, 1, true));
        }

        [Test]
        public void Brightness_NeutralChangesNothing_AndBlackStaysBlack()
        {
            Assert.AreEqual(0f, Brightness.ToExposure(1f), 0.0001f);
            Assert.AreEqual(1f, Brightness.ToExposure(1.5f), 0.0001f);
            Assert.AreEqual(0.18f, Brightness.Grey(0.18f, 1f).r, 0.002f);
            Assert.Greater(Brightness.Grey(0.18f, 1.3f).r, 0.19f);
            Assert.AreEqual(0f, Brightness.Grey(0f, 1.5f).r, 0.0001f);
        }

        /// <summary>
        /// URP looks for 2D lights only in the scenes of the build list; ours are in Addressables, so its
        /// stripping removed the light shader and a Windows build drew every room in magenta.
        /// </summary>
        [Test]
        public void TwoDLights_AreNotStrippedFromTheBuilds() =>
            Assert.IsFalse(GraphicsSettings.GetRenderPipelineSettings<URPShaderStrippingSetting>().strip2DUnusedVariants);

        [Test]
        public void TheProfile_HasGrain_SoTheBuildsKeepIt()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Data/Video/SO_VideoProfile.asset");
            Assert.IsTrue(profile.TryGet<FilmGrain>(out var grain) && grain.IsActive());
            Assert.IsTrue(profile.TryGet<ColorAdjustments>(out _));
        }
    }
}
