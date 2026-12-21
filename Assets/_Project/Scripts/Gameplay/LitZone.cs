#nullable enable

using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// A lit area (F3-01): inside it Tomás is fully visible; everywhere else counts as dark. A
    /// trigger collider on the Environment layer's trigger rules, placed where a lamp, window or
    /// fireplace lights the room. Visible in the sandbox, never only a collider (rules.md §6).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class LitZone : MonoBehaviour
    {
        private void Reset() => GetComponent<Collider2D>().isTrigger = true;
    }
}
