#nullable enable

using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Aurora.Persistence
{
    /// <summary>Newtonsoft (de)serialization of saves and settings, running migrations on read.</summary>
    public static class SaveSerializer
    {
        private static readonly JsonSerializerSettings Settings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            // Keep ISO timestamps as the strings they are — by default Json.NET turns them into
            // DateTime and hands them back in the machine's regional format.
            DateParseHandling = DateParseHandling.None
        };

        public static string ToJson(SaveData data) => JsonConvert.SerializeObject(data, Settings);

        public static string ToJson(SettingsData data) => JsonConvert.SerializeObject(data, Settings);

        /// <summary>False on any malformed or unsupported content — never throws.</summary>
        public static bool TryReadSave(string json, out SaveData data)
        {
            data = null!;
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                    return false;

                using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
                var token = JToken.ReadFrom(reader);
                if (token is not JObject obj || !SaveMigrator.TryMigrate(obj, out _))
                    return false;

                var result = obj.ToObject<SaveData>(JsonSerializer.Create(Settings));
                if (result == null)
                    return false;

                data = result;
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
            catch (System.InvalidOperationException)
            {
                return false;
            }
        }

        public static bool TryReadSettings(string json, out SettingsData data)
        {
            data = null!;
            try
            {
                var result = JsonConvert.DeserializeObject<SettingsData>(json, Settings);
                if (result == null)
                    return false;

                data = result;
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
