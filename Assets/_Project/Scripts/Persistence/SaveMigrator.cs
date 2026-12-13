#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Aurora.Persistence
{
    /// <summary>
    /// Upgrades older save JSON, one version at a time, before it is deserialized. A file with
    /// no "SaveVersion" is version 0. Each step takes the JSON of version N and returns N+1.
    /// </summary>
    public static class SaveMigrator
    {
        private static readonly Dictionary<int, Action<JObject>> Steps = new()
        {
            // v0 -> v1 (test migration, F1-06 spec item 2): v0 stored the play time as whole
            // minutes in "PlayTimeMinutes"; v1 stores seconds in "PlayTimeSeconds".
            [0] = json =>
            {
                if (json.TryGetValue("PlayTimeMinutes", out var minutes))
                {
                    json["PlayTimeSeconds"] = minutes.Value<float>() * 60f;
                    json.Remove("PlayTimeMinutes");
                }
            }
        };

        public static int VersionOf(JObject json) =>
            json.TryGetValue("SaveVersion", out var version) ? version.Value<int>() : 0;

        /// <summary>Returns false if the file is newer than this build understands.</summary>
        public static bool TryMigrate(JObject json, out int fromVersion)
        {
            fromVersion = VersionOf(json);
            if (fromVersion > SaveData.CurrentVersion)
                return false;

            for (var version = fromVersion; version < SaveData.CurrentVersion; version++)
            {
                if (!Steps.TryGetValue(version, out var step))
                    throw new InvalidOperationException($"No save migration from version {version}.");

                step(json);
                json["SaveVersion"] = version + 1;
            }

            return true;
        }
    }
}
