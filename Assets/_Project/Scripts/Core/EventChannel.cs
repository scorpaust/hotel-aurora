#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// The listeners of an event asset, shared by every copy of it. In a build, Boot is inside
    /// the player and the wings come in Addressables bundles, and each side gets its own copy of
    /// an event they both use: with the listeners on the instance, what one side raised the other
    /// never heard (found in the Web build in F2-03; the Editor has a single copy, so it always
    /// worked there). Copies are told apart from other events by asset name, so event names
    /// must be unique. Unnamed ones (created in tests) share with nobody.
    /// </summary>
    internal static class EventChannel<TListener> where TListener : Delegate
    {
        private static readonly Dictionary<string, List<TListener>> ByName = new();

        public static List<TListener> For(ScriptableObject gameEvent)
        {
            var name = gameEvent.name;
            if (string.IsNullOrEmpty(name))
                return new List<TListener>();

            if (!ByName.TryGetValue(name, out var listeners))
                ByName[name] = listeners = new List<TListener>();
            return listeners;
        }
    }
}
