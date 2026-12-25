#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace Aurora.Editor.Build
{
    /// <summary>
    /// Which scripting defines a build gets. The Editor always has <see cref="Dev"/> (F9 menu, tension
    /// panel, local telemetry); a build only has it when it was asked for, never by inheritance.
    /// </summary>
    public static class BuildDefines
    {
        public const string Dev = "AURORA_DEV";

        public static string For(string current, bool devTools, IEnumerable<string>? extra = null)
        {
            var defines = current.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(d => d.Trim())
                .Concat(extra ?? Enumerable.Empty<string>())
                .Where(d => d.Length > 0 && d != Dev);
            if (devTools)
                defines = defines.Append(Dev);

            return string.Join(";", defines.Distinct());
        }
    }
}
