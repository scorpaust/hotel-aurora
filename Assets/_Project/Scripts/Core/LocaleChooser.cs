#nullable enable

using System;
using System.Collections.Generic;

namespace Aurora.Core
{
    /// <summary>
    /// Which language to start in (F2-04 spec item 2): the saved one, else the system's or
    /// browser's, else the source language. "pt-BR" gets "pt-PT" and "en-US" gets "en".
    /// </summary>
    public static class LocaleChooser
    {
        public static string Choose(string saved, IEnumerable<string> systemLanguages, IReadOnlyList<string> available, string fallback)
        {
            if (Match(saved, available) is { } chosen)
                return chosen;

            foreach (var language in systemLanguages)
            {
                if (Match(language, available) is { } match)
                    return match;
            }

            return fallback;
        }

        private static string? Match(string code, IReadOnlyList<string> available)
        {
            if (string.IsNullOrEmpty(code))
                return null;

            foreach (var candidate in available)
            {
                if (string.Equals(candidate, code, StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }

            foreach (var candidate in available)
            {
                if (string.Equals(LanguageOf(candidate), LanguageOf(code), StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }

            return null;
        }

        private static string LanguageOf(string code)
        {
            var dash = code.IndexOfAny(new[] { '-', '_' });
            return dash < 0 ? code : code.Substring(0, dash);
        }
    }
}
