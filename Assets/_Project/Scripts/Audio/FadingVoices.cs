#nullable enable

using UnityEngine;

namespace Aurora.Audio
{
    /// <summary>
    /// A few looping AudioSources that crossfade (F4-03). A clip that fades out keeps its place, so the
    /// room's theme goes on after a chase instead of starting over. Allocates nothing while running.
    /// </summary>
    public sealed class FadingVoices
    {
        private struct Voice
        {
            public AudioSource Source;
            public float Target;
            public float Speed;
            public float Position;
        }

        private readonly Voice[] _voices;

        public FadingVoices(AudioSource[] sources)
        {
            _voices = new Voice[sources.Length];
            for (var i = 0; i < sources.Length; i++)
            {
                sources[i].loop = true;
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
                sources[i].volume = 0f;
                _voices[i].Source = sources[i];
            }
        }

        /// <summary>Volume of this clip now, 0 if it is not playing.</summary>
        public float VolumeOf(AudioClip? clip)
        {
            foreach (var voice in _voices)
            {
                if (clip != null && voice.Source.clip == clip && voice.Source.isPlaying)
                    return voice.Source.volume;
            }

            return 0f;
        }

        /// <summary>Fades to this clip and everything else out. Null = silence. The clip already playing just changes volume.</summary>
        public void Play(AudioClip? clip, float volume, float seconds, bool fromStart = false)
        {
            var chosen = clip == null ? -1 : Find(clip);
            for (var i = 0; i < _voices.Length; i++)
            {
                ref var voice = ref _voices[i];
                var target = i == chosen ? volume : 0f;
                voice.Target = target;
                voice.Speed = Mathf.Max(target, voice.Source.volume, 0.01f) / Mathf.Max(0.01f, seconds);
            }

            if (chosen < 0)
                return;

            ref var next = ref _voices[chosen];
            if (next.Source.clip != clip)
            {
                next.Source.Stop();
                next.Source.clip = clip;
                next.Source.volume = 0f;
                next.Position = 0f;
            }

            if (next.Source.isPlaying || volume <= 0f)
                return;
            next.Source.Play();
            if (!fromStart && next.Position > 0f)
                next.Source.time = next.Position;
        }

        public void Tick(float deltaTime)
        {
            for (var i = 0; i < _voices.Length; i++)
            {
                ref var voice = ref _voices[i];
                if (Mathf.Approximately(voice.Source.volume, voice.Target))
                {
                    if (voice.Target <= 0f && voice.Source.isPlaying)
                    {
                        voice.Position = voice.Source.time;
                        voice.Source.Stop();
                    }

                    continue;
                }

                voice.Source.volume = Mathf.MoveTowards(voice.Source.volume, voice.Target, voice.Speed * deltaTime);
            }
        }

        // The voice that already has the clip, else a silent one, else the quietest.
        private int Find(AudioClip clip)
        {
            var best = 0;
            for (var i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Source.clip == clip)
                    return i;
                if (_voices[i].Source.volume < _voices[best].Source.volume)
                    best = i;
            }

            return best;
        }
    }
}
