#nullable enable

namespace Aurora.Persistence
{
    /// <summary>
    /// Player settings, kept in their own file so a broken or deleted progress slot never takes
    /// them along (codespec.md §7). F4-01/F4-02 fill in the actual options.
    /// </summary>
    public sealed class SettingsData
    {
        public const int CurrentVersion = 1;

        public int SettingsVersion { get; set; } = CurrentVersion;
        public string LocaleCode { get; set; } = "pt-PT";
        public string BindingOverridesJson { get; set; } = string.Empty;
        public float MasterVolume { get; set; } = 1f;
    }
}
