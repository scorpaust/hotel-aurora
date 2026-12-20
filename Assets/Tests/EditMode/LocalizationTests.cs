using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Aurora.Core;
using Aurora.Editor;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    public class LocalizationTests
    {
        private static readonly string[] Locales = { "pt-PT", "en" };

        private static LocalizationReport.Text Text(string key, string pt, string en, string table = "UI")
        {
            var values = new Dictionary<string, string> { ["pt-PT"] = pt };
            if (en != null)
                values["en"] = en;
            return new LocalizationReport.Text(table, key, values);
        }

        private static List<LocalizationReport.Issue> Report(params LocalizationReport.Text[] texts) =>
            LocalizationReport.Build(texts, Locales, "pt-PT", _ => true, new string[0]);

        [Test]
        public void Report_KeyWithoutEnglish_IsAnError()
        {
            var issues = Report(Text("a.b", "Olá", "Hello"), Text("a.c", "Adeus", null));

            Assert.AreEqual(1, issues.Count);
            Assert.IsTrue(issues[0].IsError);
            StringAssert.Contains("a.c", issues[0].Message);
            StringAssert.Contains("en", issues[0].Message);
        }

        [Test]
        public void Report_FindsMismatchedVariables_AndRepeatedKeys()
        {
            Assert.IsTrue(Report(Text("a.b", "Na mão: {0}", "In hand")).Single().IsError);
            Assert.IsTrue(Report(Text("a.b", "Um", "One"), Text("a.b", "Um", "One", "Items")).Single().IsError);
        }

        [Test]
        public void Report_WarnsAboutLongTexts_ButNotAboutAFewLetters()
        {
            Assert.IsFalse(Report(Text("a.b", "Planta baixa", "A very long floor plan title")).Single().IsError);
            Assert.IsEmpty(Report(Text("a.b", "Sim", "Maybe")));
        }

        [Test]
        public void Report_FindsOrphans_AndKeysThatDoNotExist()
        {
            var issues = LocalizationReport.Build(new[] { Text("a.b", "Um", "One") }, Locales, "pt-PT", _ => false, new[] { "a.missing" });

            Assert.AreEqual(2, issues.Count);
            Assert.IsTrue(issues[0].IsError, "a key the interface asks for");
            StringAssert.Contains("a.missing", issues[0].Message);
            Assert.IsFalse(issues[1].IsError, "an unused key");
        }

        [Test]
        public void Project_HasNothingToReport()
        {
            Assert.Greater(LocalizationReportMenu.ReadTexts().Count, 100, "the tables were found");
            Assert.IsEmpty(LocalizationReportMenu.Build().Select(i => i.Message));
        }

        [Test]
        public void EveryTable_IsLoadedByTheGame()
        {
            CollectionAssert.AreEquivalent(
                UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollections().Select(c => c.TableCollectionName),
                LocalizationService.TableNames);
        }

        [TestCase("en", "pt-PT", ExpectedResult = "en", TestName = "Locale_SavedWins")]
        [TestCase("", "pt-PT", ExpectedResult = "pt-PT", TestName = "Locale_System")]
        [TestCase("", "pt-BR", ExpectedResult = "pt-PT", TestName = "Locale_OtherPortuguese")]
        [TestCase("", "en-US", ExpectedResult = "en", TestName = "Locale_OtherEnglish")]
        [TestCase("", "fr-FR", ExpectedResult = "pt-PT", TestName = "Locale_UnknownFallsBack")]
        [TestCase("xx", "en", ExpectedResult = "en", TestName = "Locale_SavedNoLongerExists")]
        public string Chooser(string saved, string system) => LocaleChooser.Choose(saved, new[] { string.Empty, system }, Locales, "pt-PT");

        [Test]
        public void Fonts_HaveEveryCharacterOfEveryText()
        {
            var characters = LocalizationReportMenu.ReadTexts().SelectMany(t => t.Values.Values).SelectMany(v => v)
                .Concat("«»—–ãõçêÃÕÇÊ").Where(c => !char.IsControl(c)).Distinct().ToList();

            // Limelight is for titles only, which never carry the arrow symbols.
            foreach (var name in new[] { "CormorantGaramond-Medium", "CormorantGaramond-Bold", "Limelight-Regular" })
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>($"Assets/_Project/UI/Fonts/{name}.ttf");
                var missing = characters.Where(c => !font.HasCharacter(c) && !(name.StartsWith("Limelight") && "←→↑↓◀▶".IndexOf(c) >= 0));
                Assert.IsEmpty(missing, name);
            }
        }

        [Test]
        public void Interface_HasNoHardCodedText()
        {
            var known = LocalizationReportMenu.ReadTexts().Select(t => t.Key).ToHashSet();
            var found = new List<string>();

            foreach (var path in Directory.GetFiles("Assets/_Project/UI", "*.uxml", SearchOption.AllDirectories))
                found.AddRange(Regex.Matches(File.ReadAllText(path), @"\btext=""([^""]+)""").Cast<Match>()
                    .Select(m => m.Groups[1].Value).Where(t => !known.Contains(t)).Select(t => $"{path}: {t}"));

            foreach (var path in Directory.GetFiles("Assets/_Project/Scripts/UI", "*.cs", SearchOption.AllDirectories))
                found.AddRange(Regex.Matches(File.ReadAllText(path), @"(?:\.text\s*=\s*|new (?:Label|Button)\()\$?""([^""]*[A-Za-z]{2,}[^""]*)""").Cast<Match>()
                    .Select(m => $"{path}: {m.Groups[1].Value}"));

            Assert.IsEmpty(found);
        }
    }
}
