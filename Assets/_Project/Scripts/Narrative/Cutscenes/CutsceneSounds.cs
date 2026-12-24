#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>Plays the CutsceneSoundTracks of one cutscene on ordinary AudioSources (F4-04).</summary>
    public sealed class CutsceneSounds
    {
        /// <summary>After a hitch, a footstep this late is better not heard at all.</summary>
        private const double TooLate = 0.5;

        private sealed class Cue
        {
            public TimelineClip Clip = null!;
            public CutsceneSoundClip Sound = null!;
            public AudioSource Source = null!;
            public bool Started;
            public bool Ended;
        }

        private readonly List<Cue> _cues = new();

        public void Collect(PlayableDirector director, TimelineAsset timeline)
        {
            _cues.Clear();
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track is not CutsceneSoundTrack || track.mutedInHierarchy || director.GetGenericBinding(track) is not AudioSource source || source == null)
                    continue;
                foreach (var clip in track.GetClips())
                {
                    if (clip.asset is CutsceneSoundClip { Sound: not null } sound)
                        _cues.Add(new Cue { Clip = clip, Sound = sound, Source = source });
                }
            }
        }

        public void Tick(double time)
        {
            for (var i = 0; i < _cues.Count; i++)
            {
                var cue = _cues[i];
                if (cue.Ended || cue.Source == null || time < cue.Clip.start)
                    continue;
                if (!cue.Sound.Loop)
                {
                    cue.Ended = true;
                    if (time < cue.Clip.start + TooLate)
                        cue.Source.PlayOneShot(cue.Sound.Sound, cue.Sound.Volume);
                    continue;
                }

                if (time >= cue.Clip.end)
                {
                    cue.Ended = true;
                    cue.Source.Stop();
                    continue;
                }

                cue.Source.volume = cue.Sound.Volume * cue.Clip.EvaluateMixIn(time) * cue.Clip.EvaluateMixOut(time);
                if (cue.Started)
                    continue;
                cue.Started = true;
                cue.Source.clip = cue.Sound.Sound;
                cue.Source.loop = true;
                cue.Source.Play();
            }
        }

        public void Stop()
        {
            foreach (var cue in _cues)
            {
                if (cue.Source != null)
                    cue.Source.Stop();
            }

            _cues.Clear();
        }
    }
}
