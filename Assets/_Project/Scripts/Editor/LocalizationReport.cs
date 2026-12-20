#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Aurora.Editor
{
    /// <summary>
    /// What is wrong with the texts (F2-04 spec item 6). Pure: LocalizationReportMenu feeds it the
    /// real tables, tests feed it made-up ones.
    /// </summary>
    public static class LocalizationReport
    {
        public const float LengthLimit = 1.4f;

        // "Slot" -> "Ranura" is over 140% too, but a few letters never break a layout.
        private const int LengthSlack = 6;

        private static readonly Regex Placeholder = new(@"\{(\d+)", RegexOptions.Compiled);

        public sealed class Text
        {
            public Text(string table, string key, IReadOnlyDictionary<string, string> values)
            {
                Table = table;
                Key = key;
                Values = values;
            }

            public string Table { get; }
            public string Key { get; }

            /// <summary>Locale code -> text; a language without the text is simply absent.</summary>
            public IReadOnlyDictionary<string, string> Values { get; }
        }

        public readonly struct Issue
        {
            public Issue(bool isError, string message)
            {
                IsError = isError;
                Message = message;
            }

            public bool IsError { get; }
            public string Message { get; }
            public override string ToString() => Message;
        }

        public static List<Issue> Build(IReadOnlyList<Text> texts, IReadOnlyList<string> locales, string source,
            System.Func<string, bool> isUsed, IEnumerable<string> requestedKeys)
        {
            var issues = new List<Issue>();
            foreach (var text in texts)
            {
                var name = $"{text.Table} / {text.Key}";
                foreach (var locale in locales)
                {
                    if (!text.Values.TryGetValue(locale, out var value) || string.IsNullOrWhiteSpace(value))
                        issues.Add(new Issue(true, $"{name}: sem texto em {locale}"));
                }

                if (text.Values.TryGetValue(source, out var original) && !string.IsNullOrWhiteSpace(original))
                    CompareWithSource(text, name, source, original, issues);

                if (!isUsed(text.Key))
                    issues.Add(new Issue(false, $"{name}: chave órfã, ninguém a usa"));
            }

            foreach (var repeated in texts.GroupBy(t => t.Key).Where(g => g.Count() > 1))
                issues.Add(new Issue(true, $"{repeated.Key}: repetida em {string.Join(", ", repeated.Select(t => t.Table))}"));

            var known = new HashSet<string>(texts.Select(t => t.Key));
            foreach (var key in requestedKeys.Distinct().Where(k => !known.Contains(k)))
                issues.Add(new Issue(true, $"{key}: usada pela interface mas não existe em nenhuma tabela"));

            return issues.OrderByDescending(i => i.IsError).ToList();
        }

        private static void CompareWithSource(Text text, string name, string source, string original, List<Issue> issues)
        {
            foreach (var pair in text.Values)
            {
                if (pair.Key == source || string.IsNullOrWhiteSpace(pair.Value))
                    continue;

                if (!PlaceholdersOf(original).SetEquals(PlaceholdersOf(pair.Value)))
                    issues.Add(new Issue(true, $"{name}: as variáveis {{0}}… em {pair.Key} não são as mesmas de {source}"));

                if (pair.Value.Length > original.Length * LengthLimit && pair.Value.Length - original.Length >= LengthSlack)
                    issues.Add(new Issue(false, $"{name}: {pair.Key} tem {pair.Value.Length} letras contra {original.Length}, pode não caber"));
            }
        }

        private static HashSet<string> PlaceholdersOf(string text) =>
            new(Placeholder.Matches(text).Cast<Match>().Select(m => m.Groups[1].Value));
    }
}
