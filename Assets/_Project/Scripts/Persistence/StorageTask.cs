#nullable enable

using System;
using UnityEngine;

namespace Aurora.Persistence
{
    /// <summary>Runs file work where each platform allows it; see SaveService and WebSaveSync.</summary>
    internal static class StorageTask
    {
        public static async Awaitable RunAsync(Action work)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            work();
            WebSaveSync.Flush();
            await Awaitable.NextFrameAsync();
#else
            await Awaitable.BackgroundThreadAsync();
            Exception? failure = null;
            try
            {
                work();
            }
            catch (Exception e)
            {
                failure = e;
            }

            await Awaitable.MainThreadAsync();
            if (failure != null)
                throw failure;
#endif
        }
    }
}
