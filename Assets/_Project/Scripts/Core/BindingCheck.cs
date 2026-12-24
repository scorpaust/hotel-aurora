#nullable enable

namespace Aurora.Core
{
    /// <summary>What would happen if a control took a key (F4-02).</summary>
    public enum BindingCheck
    {
        Free,
        /// <summary>It is already its own.</summary>
        Same,
        /// <summary>Another control has it: they would swap.</summary>
        Taken,
        /// <summary>Always means the same thing (arrows, Esc, Start…): it cannot be given away.</summary>
        Reserved
    }
}
