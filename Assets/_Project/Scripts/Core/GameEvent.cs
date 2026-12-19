#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    [CreateAssetMenu(menuName = "Aurora/Events/Game Event", fileName = "SO_NewGameEvent")]
    public sealed class GameEvent : ScriptableObject
    {
        private List<Action>? _listeners;

        private List<Action> Listeners => _listeners ??= EventChannel<Action>.For(this);

        public void Raise()
        {
            var snapshot = Listeners.ToArray();
            foreach (var listener in snapshot)
                listener?.Invoke();
        }

        public void Register(Action listener)
        {
            if (!Listeners.Contains(listener))
                Listeners.Add(listener);
        }

        public void Unregister(Action listener)
        {
            Listeners.Remove(listener);
        }
    }
}
