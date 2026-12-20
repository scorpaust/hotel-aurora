#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Aurora.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace Aurora.Editor
{
    /// <summary>"Aurora/Localization/Report": LocalizationReport over the project's tables, code, UXML, data and scenes.</summary>
    public static class LocalizationReportMenu
    {
        private const string LocalizationFolder = "Assets/_Project/Localization";
        private static readonly string[] SearchedFolders = { "Assets/_Project", "Assets/Tests/Scenes" };
        private static readonly string[] SearchedExtensions = { ".cs", ".uxml", ".asset", ".unity", ".prefab" };

        private static readonly Regex KeyLike = new(@"[A-Za-z0-9_]+(?:\.[A-Za-z0-9_-]+)+", RegexOptions.Compiled);
        private static readonly Regex BuiltKey = new(@"\$""([a-z0-9_.]+\.)\{", RegexOptions.Compiled);
        private static readonly Regex RequestedInCode = new(@"UiText\.(?:Get|Format)\(""([^""]+)""", RegexOptions.Compiled);
        private static readonly Regex RequestedInUxml = new(@"\btext=""([^""]+)""", RegexOptions.Compiled);

        [MenuItem("Aurora/Localization/Report")]
        public static void Run()
        {
            var issues = Build();
            foreach (var issue in issues)
            {
                if (issue.IsError)
                    Debug.LogError($"[Localization] {issue}");
                else
                    Debug.LogWarning($"[Localization] {issue}");
            }

            Debug.Log($"[Localization] {issues.Count(i => i.IsError)} erro(s), {issues.Count(i => !i.IsError)} aviso(s).");
        }

        public static List<LocalizationReport.Issue> Build()
        {
            var texts = ReadTexts();
            var locales = LocalizationEditorSettings.GetLocales().Select(l => l.Identifier.Code).ToList();
            var mentioned = new HashSet<string>();
            var prefixes = new HashSet<string>();
            var requested = new HashSet<string>();

            foreach (var path in SearchedFiles())
            {
                var content = File.ReadAllText(path);
                foreach (Match match in KeyLike.Matches(content))
                    mentioned.Add(match.Value);

                var isCode = path.EndsWith(".cs", StringComparison.Ordinal);
                if (isCode)
                {
                    foreach (Match match in BuiltKey.Matches(content))
                        prefixes.Add(match.Groups[1].Value);
                }

                if (isCode || path.EndsWith(".uxml", StringComparison.Ordinal))
                {
                    foreach (Match match in (isCode ? RequestedInCode : RequestedInUxml).Matches(content))
                        requested.Add(match.Groups[1].Value);
                }
            }

            return LocalizationReport.Build(texts, locales, LocalizationService.SourceLocale,
                key => mentioned.Contains(key) || prefixes.Any(p => key.StartsWith(p, StringComparison.Ordinal)), requested);
        }

        public static List<LocalizationReport.Text> ReadTexts()
        {
            var texts = new List<LocalizationReport.Text>();
            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            {
                foreach (var shared in collection.SharedData.Entries)
                {
                    var values = new Dictionary<string, string>();
                    foreach (var table in collection.StringTables)
                    {
                        if (table.GetEntry(shared.Id) is { } entry && !string.IsNullOrEmpty(entry.Value))
                            values[table.LocaleIdentifier.Code] = entry.Value;
                    }

                    texts.Add(new LocalizationReport.Text(collection.TableCollectionName, shared.Key, values));
                }
            }

            return texts;
        }

        private static IEnumerable<string> SearchedFiles() =>
            SearchedFolders.SelectMany(f => Directory.EnumerateFiles(f, "*.*", SearchOption.AllDirectories))
                .Select(p => p.Replace('\\', '/'))
                .Where(p => SearchedExtensions.Contains(Path.GetExtension(p)) && !p.StartsWith(LocalizationFolder, StringComparison.Ordinal));
    }
}
