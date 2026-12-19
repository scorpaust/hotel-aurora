#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    public abstract class GameEvent<T> : ScriptableObject
    {
        private List<Action<T>>? _listeners;

        private List<Action<T>> Listeners => _listeners ??= EventChannel<Action<T>>.For(this);

        public void Raise(T value)
        {
            var snapshot = Listeners.ToArray();
            foreach (var listener in snapshot)
                listener?.Invoke(value);
        }

        public void Register(Action<T> listener)
        {
            if (!Listeners.Contains(listener))
                Listeners.Add(listener);
        }

        public void Unregister(Action<T> listener)
        {
            Listeners.Remove(listener);
        }
    }
}
