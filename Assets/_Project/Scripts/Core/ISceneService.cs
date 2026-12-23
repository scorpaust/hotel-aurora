#nullable enable

using System;
using System.Threading;
using UnityEngine;

namespace Aurora.Core
{
    public interface ISceneService
    {
        event Action<string, float> LoadProgressChanged;

        Awaitable LoadAdditiveAsync(string sceneName, CancellationToken cancellationToken = default);
        Awaitable UnloadAsync(string sceneName, CancellationToken cancellationToken = default);

        bool IsLoaded(string sceneName);

        /// <summary>F4-01: leaves only this scene, whoever opened the others (in the Editor, Play from any scene).</summary>
        Awaitable UnloadAllExceptAsync(string sceneName, CancellationToken cancellationToken = default);
    }
}
