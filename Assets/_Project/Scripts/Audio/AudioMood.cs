#nullable enable

using System;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Audio
{
    /// <summary>
    /// How the whole mix sounds in a situation (F4-03): changes in dB per group, plus a low-pass and a
    /// reverb. Set by script instead of mixer snapshots because the Web build only supports group
    /// volumes: there the filters do nothing and the volumes alone have to tell the story.
    /// </summary>
    public readonly struct AudioMood : IEquatable<AudioMood>
    {
        public const float OpenCutoff = 22000f;
        public const float NoReverb = -10000f;

        public readonly float MusicDb;
        public readonly float SfxDb;
        public readonly float AmbienceDb;
        public readonly float MusicCutoff;
        public readonly float WorldCutoff;
        public readonly float WorldReverb;

        public AudioMood(float musicDb, float sfxDb, float ambienceDb, float musicCutoff = OpenCutoff, float worldCutoff = OpenCutoff, float worldReverb = NoReverb)
        {
            MusicDb = musicDb;
            SfxDb = sfxDb;
            AmbienceDb = ambienceDb;
            MusicCutoff = musicCutoff;
            WorldCutoff = worldCutoff;
            WorldReverb = worldReverb;
        }

        public static readonly AudioMood Normal = new(0f, 0f, 0f);
        // The effects barely drop: inside a wardrobe, listening for steps is the game.
        public static readonly AudioMood Hiding = new(-9f, -2f, -7f, 900f, 2500f);
        public static readonly AudioMood Chasing = new(0f, 0f, -8f);
        public static readonly AudioMood Remembering = new(0f, -4f, -12f, OpenCutoff, 5000f, -600f);
        public static readonly AudioMood Pausing = new(-10f, 0f, 0f, 1200f);

        public static AudioMood For(GameState state, bool hidden, bool inMemory)
        {
            if (state == GameState.Paused)
                return Pausing;
            if (state == GameState.MainMenu)
                return Normal;
            if (hidden)
                return Hiding;
            if (inMemory)
                return Remembering;
            return state == GameState.Chase ? Chasing : Normal;
        }

        public bool Equals(AudioMood other) =>
            MusicDb == other.MusicDb && SfxDb == other.SfxDb && AmbienceDb == other.AmbienceDb &&
            MusicCutoff == other.MusicCutoff && WorldCutoff == other.WorldCutoff && WorldReverb == other.WorldReverb;

        public override bool Equals(object? obj) => obj is AudioMood other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(MusicDb, SfxDb, AmbienceDb, MusicCutoff, WorldCutoff, WorldReverb);

        /// <summary>Cutoffs move in octaves, the way they are heard; everything else in a straight line.</summary>
        public static AudioMood Lerp(in AudioMood a, in AudioMood b, float t) => new(
            Mathf.Lerp(a.MusicDb, b.MusicDb, t),
            Mathf.Lerp(a.SfxDb, b.SfxDb, t),
            Mathf.Lerp(a.AmbienceDb, b.AmbienceDb, t),
            LerpOctaves(a.MusicCutoff, b.MusicCutoff, t),
            LerpOctaves(a.WorldCutoff, b.WorldCutoff, t),
            Mathf.Lerp(a.WorldReverb, b.WorldReverb, t));

        private static float LerpOctaves(float a, float b, float t) => a * Mathf.Pow(b / a, t);
    }
}
