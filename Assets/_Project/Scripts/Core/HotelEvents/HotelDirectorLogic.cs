#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// The living hotel's pacing (F3-03, codespec §5.19), pure and testable. A hidden tension 0–1
    /// rises with time in a room, noise and the lantern revealing the past, and falls after each
    /// event. Each kind has a threshold and its own cooldown, plus a global cooldown and at most two
    /// events a minute. Nothing is random: of the kinds that are due, the one longest overdue
    /// (time since last ÷ its cooldown) wins, ties by list order, and the last kind never repeats.
    /// </summary>
    public sealed class HotelDirectorLogic
    {
        public const float RoomRisePerSecond = 0.006f;
        public const float NewRoomBonus = 0.1f;
        public const float RevealRisePerSecond = 0.01f;
        public const float HiddenFallPerSecond = 0.01f;
        public const float HiddenFloor = 0.2f;
        public const float CalmCap = 0.3f;
        public const float RoomChangeFactor = 0.8f;
        public const float AfterLoadTension = 0.15f;
        public const float NoiseWindowSeconds = 2f;
        public const float NoiseWindowCap = 0.1f;
        public const float AmbientGlobalCooldown = 45f;
        public const float DangerGlobalCooldown = 60f;
        public const float RoomQuietSeconds = 8f;
        public const float LoadQuietSeconds = 5f;
        public const float RestartQuietSeconds = 10f;
        public const float BurstWindowSeconds = 60f;
        public const int BurstMax = 2;

        private readonly Dictionary<HotelEventKind, float> _lastFired = new();
        private readonly Queue<float> _recent = new();
        private float _noiseWindowStart;
        private float _noiseInWindow;

        public float Tension { get; private set; }
        public float Now { get; private set; }
        public float GlobalCooldown { get; private set; }
        public float QuietFor { get; private set; }
        public HotelEventKind? LastKind { get; private set; }

        /// <summary>Advances time and moves the tension (does not fire anything).</summary>
        /// <param name="riseScale">Sandbox testing only: makes the tension build faster (1 = the game's pace).</param>
        public void Tick(float deltaTime, in HotelDirectorInput input, float riseScale = 1f)
        {
            Now += deltaTime;
            GlobalCooldown = Mathf.Max(0f, GlobalCooldown - deltaTime);
            QuietFor = Mathf.Max(0f, QuietFor - deltaTime);
            if (!input.CanFire)
                return; // a conversation, a memory, a chase: the hotel holds its breath

            if (input.Hidden)
            {
                if (Tension > HiddenFloor)
                    Tension = Mathf.Max(HiddenFloor, Tension - HiddenFallPerSecond * deltaTime);
            }
            else
            {
                Tension += RoomRisePerSecond * riseScale * deltaTime;
            }

            if (input.RevealingPast)
                Tension += RevealRisePerSecond * riseScale * deltaTime; // the hotel answers whoever remembers

            Tension = Mathf.Clamp(Tension, 0f, input.CalmRoom ? CalmCap : 1f);
        }

        /// <summary>A noise Tomás made (Quiet 0.01, Loud 0.04, Gasp 0.1), capped per 2 s window.</summary>
        public void Noise(float amount)
        {
            if (Now - _noiseWindowStart >= NoiseWindowSeconds)
            {
                _noiseWindowStart = Now;
                _noiseInWindow = 0f;
            }

            var added = Mathf.Min(amount, NoiseWindowCap - _noiseInWindow);
            if (added <= 0f)
                return;
            _noiseInWindow += added;
            Tension = Mathf.Min(1f, Tension + added);
        }

        public static float NoiseAmount(NoiseKind kind) => kind switch
        {
            NoiseKind.Quiet => 0.01f,
            NoiseKind.Loud => 0.04f,
            _ => 0.1f
        };

        public void EnteredRoom(bool firstVisit)
        {
            Tension = Mathf.Min(1f, Tension * RoomChangeFactor + (firstVisit ? NewRoomBonus : 0f));
            QuietFor = Mathf.Max(QuietFor, RoomQuietSeconds);
        }

        public void Loaded()
        {
            Tension = AfterLoadTension;
            QuietFor = Mathf.Max(QuietFor, LoadQuietSeconds);
        }

        public void Restarted()
        {
            Tension = AfterLoadTension;
            QuietFor = Mathf.Max(QuietFor, RestartQuietSeconds);
        }

        /// <summary>Whether <paramref name="kind"/> could be picked now.</summary>
        public bool IsEligible(HotelEventKind kind, HotelEventTuning tuning, in HotelDirectorInput input)
        {
            if (!input.CanFire || QuietFor > 0f || GlobalCooldown > 0f || BurstFull())
                return false;
            if (LastKind == kind || Tension < tuning.Threshold)
                return false;
            if (tuning.Dangerous && input.DangerBlocked)
                return false;
            if (!tuning.Dangerous && (kind == HotelEventKind.Bell || kind == HotelEventKind.Voices) && !input.BubblesQuiet)
                return false;
            return !_lastFired.TryGetValue(kind, out var last) || Now - last >= tuning.CooldownSeconds;
        }

        /// <summary>
        /// The candidate to fire now, or -1. Candidates are the room's events in authoring order.
        /// </summary>
        public int Pick(IReadOnlyList<HotelEventKind> kinds, IReadOnlyList<HotelEventTuning> tunings, in HotelDirectorInput input)
        {
            var best = -1;
            var bestScore = float.NegativeInfinity;
            for (var i = 0; i < kinds.Count; i++)
            {
                if (!IsEligible(kinds[i], tunings[i], input))
                    continue;
                // Never fired = as overdue as can be.
                var score = _lastFired.TryGetValue(kinds[i], out var last)
                    ? (Now - last) / Mathf.Max(1f, tunings[i].CooldownSeconds)
                    : float.MaxValue;
                if (score > bestScore)
                {
                    best = i;
                    bestScore = score;
                }
            }

            return best;
        }

        /// <summary>
        /// It happened (picked by the director, or scripted: scripted events count too, so the
        /// director never stacks another one right after).
        /// </summary>
        public void Record(HotelEventKind kind, HotelEventTuning tuning)
        {
            _lastFired[kind] = Now;
            LastKind = kind;
            _recent.Enqueue(Now);
            GlobalCooldown = tuning.Dangerous ? DangerGlobalCooldown : AmbientGlobalCooldown;
            Tension = kind == HotelEventKind.CollapsingRoom ? 0.1f : Mathf.Max(0f, Tension - tuning.Cost);
        }

        private bool BurstFull()
        {
            while (_recent.Count > 0 && Now - _recent.Peek() >= BurstWindowSeconds)
                _recent.Dequeue();
            return _recent.Count >= BurstMax;
        }

        /// <summary>Tests and the dev overlay only.</summary>
        public void SetTension(float value) => Tension = Mathf.Clamp01(value);
    }
}
