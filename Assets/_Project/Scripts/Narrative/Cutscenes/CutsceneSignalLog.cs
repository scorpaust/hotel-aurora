#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace Aurora.Narrative
{
    /// <summary>Remembers which signals Timeline already delivered to this object, so that none is delivered twice (F4-04).</summary>
    [AddComponentMenu("")]
    public sealed class CutsceneSignalLog : MonoBehaviour, INotificationReceiver
    {
        private readonly HashSet<INotification> _delivered = new();

        public void Clear() => _delivered.Clear();
        public bool Has(INotification notification) => _delivered.Contains(notification);
        public void OnNotify(Playable origin, INotification notification, object context) => _delivered.Add(notification);
    }
}
