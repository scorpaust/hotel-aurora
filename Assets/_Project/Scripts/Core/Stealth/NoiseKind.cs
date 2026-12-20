#nullable enable

namespace Aurora.Core
{
    /// <summary>
    /// What a noise means to an enemy (F3-01). Quiet: a step, nudges suspicion but never past
    /// Suspicious. Loud: running, glass, a falling object or breathing heard up close, sends it
    /// searching. Gasp: Tomás broke his held breath; Alert if the enemy is near, searching if not.
    /// No noise on its own ever makes an enemy Alert from afar.
    /// </summary>
    public enum NoiseKind
    {
        Quiet,
        Loud,
        Gasp
    }
}
