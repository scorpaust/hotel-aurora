#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    public static class Services
    {
        private static readonly Dictionary<Type, object> Registry = new();

        public static void Register<T>(T instance) where T : class
        {
            Registry[typeof(T)] = instance ?? throw new ArgumentNullException(nameof(instance));
        }

        public static T Get<T>() where T : class
        {
            if (Registry.TryGetValue(typeof(T), out var instance))
                return (T)instance;

            throw new InvalidOperationException($"Service of type {typeof(T)} is not registered.");
        }

        public static bool TryGet<T>(out T instance) where T : class
        {
            if (Registry.TryGetValue(typeof(T), out var value))
            {
                instance = (T)value;
                return true;
            }

            instance = null!;
            return false;
        }

        /// <summary>Removes <paramref name="instance"/> if it is still the registered one (a destroyed scene object).</summary>
        public static void Unregister<T>(T instance) where T : class
        {
            if (Registry.TryGetValue(typeof(T), out var current) && ReferenceEquals(current, instance))
                Registry.Remove(typeof(T));
        }

        public static void Reset()
        {
            Registry.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnDomainReload()
        {
            Reset();
        }
    }
}
