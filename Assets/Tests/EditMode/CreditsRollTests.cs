#nullable enable

using System.Linq;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;

namespace Aurora.Tests.EditMode
{
    // F4-06: the credits rise on their own, can be hurried or taken back, and stop on the last line.
    public sealed class CreditsRollTests
    {
        private const float End = 1000f;

        [Test]
        public void TheyWait_ThenRise_AndStopAtTheEnd()
        {
            var roll = new CreditsRoll(50f);
            roll.Restart(0f, 1f);
            roll.Tick(0.5f, 0, End);
            Assert.AreEqual(0f, roll.Offset);
            roll.Tick(1f, 0, End);
            Assert.AreEqual(50f, roll.Offset, 0.01f);
            for (var i = 0; i < 100; i++)
                roll.Tick(1f, 0, End);
            Assert.AreEqual(End, roll.Offset);
        }

        [Test]
        public void ThePlayer_HurriesThemAndGoesBack_ButNeverPastTheStart()
        {
            var roll = new CreditsRoll(50f);
            roll.Restart(0f, 10f);
            roll.Tick(1f, 1, End);
            Assert.Greater(roll.Offset, 50f, "no waiting for whoever hurries");
            roll.Tick(60f, -1, End);
            Assert.AreEqual(0f, roll.Offset);
            roll.Tick(5f, 0, End);
            Assert.AreEqual(0f, roll.Offset, "going back keeps them still, to be read");
            roll.Tick(0.1f, 1, End);
            var moved = roll.Offset;
            roll.Tick(1f, 0, End);
            Assert.AreEqual(moved + 50f, roll.Offset, 0.01f, "and forward sets them going again");
        }

        [Test]
        public void TextShorterThanItsPage_StaysStill()
        {
            var roll = new CreditsRoll(50f);
            roll.Restart(0f, 0f);
            roll.Tick(5f, 0, -300f);
            Assert.AreEqual(0f, roll.Offset);
        }

        [Test]
        public void TheProjectsCredits_NameEveryOrigin()
        {
            var credits = AssetDatabase.LoadAssetAtPath<CreditsDefinition>("Assets/_Project/Data/SO_Credits.asset");
            Assert.IsNotNull(credits);
            var written = string.Join("\n", credits.Sections.Concat(credits.Licences).SelectMany(s => s.Names.Append(s.Legal)));
            foreach (var origin in new[] { "Dinis Miguel Costa", "Not Jam", "Sorkin Type", "Cormorant", "Newton-King", "SmartFormat", "Oniguruma", "FidelityFX", "Permission is hereby granted", "Reserved Font Name", "SIL OPEN FONT LICENSE" })
                StringAssert.Contains(origin, written);
            Assert.IsTrue(credits.Sections.All(s => string.IsNullOrEmpty(s.Legal)), "legal texts have their own page");
        }
    }
}
