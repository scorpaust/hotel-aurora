#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>
    /// The signals of one cutscene (F4-04). What a scene changes in the game is said by its signals, so they
    /// must all arrive exactly once whether it is watched or skipped: Timeline delivers them as it plays, and
    /// DeliverMissing hands over the rest, in order, when it ends.
    /// </summary>
    public sealed class CutsceneSignals
    {
        private readonly List<(SignalEmitter signal, GameObject receiver, CutsceneSignalLog log)> _signals = new();

        /// <summary>Before the director starts: it looks for receivers only then.</summary>
        public void Collect(PlayableDirector director, TimelineAsset timeline)
        {
            _signals.Clear();
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track.mutedInHierarchy || ReceiverOf(director, timeline, track) is not { } receiver)
                    continue;
                foreach (var marker in track.GetMarkers())
                {
                    if (marker is not SignalEmitter signal)
                        continue;
                    if (!receiver.TryGetComponent<CutsceneSignalLog>(out var log))
                        log = receiver.AddComponent<CutsceneSignalLog>();
                    log.Clear();
                    _signals.Add((signal, receiver, log));
                }
            }

            _signals.Sort((a, b) => a.signal.time.CompareTo(b.signal.time));
        }

        public void DeliverMissing()
        {
            // A copy: what a signal sets off could start collecting again.
            foreach (var (signal, receiver, log) in _signals.ToArray())
            {
                if (receiver == null || log.Has(signal))
                    continue;
                foreach (var listener in receiver.GetComponents<INotificationReceiver>())
                {
                    try
                    {
                        listener.OnNotify(Playable.Null, signal, null);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e, receiver); // one broken effect must not hold the player in the scene
                    }
                }
            }
        }

        private static GameObject? ReceiverOf(PlayableDirector director, TimelineAsset timeline, TrackAsset track) =>
            track == timeline.markerTrack
                ? director.gameObject
                : director.GetGenericBinding(track) switch
                {
                    GameObject go when go != null => go,
                    Component component when component != null => component.gameObject,
                    _ => null
                };
    }
}
