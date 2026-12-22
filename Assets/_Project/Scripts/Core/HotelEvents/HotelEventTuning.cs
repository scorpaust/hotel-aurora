#nullable enable

using System;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// How the director treats one kind of event (F3-03). Starting numbers from the director of
    /// fear; tuned by playing. Lives on HotelEventDefinition.
    /// </summary>
    [Serializable]
    public sealed class HotelEventTuning
    {
        [Tooltip("Tension needed before the director picks it.")]
        [SerializeField, Range(0f, 1f)] private float _threshold = 0.35f;
        [Tooltip("How much tension it releases when it happens.")]
        [SerializeField, Range(0f, 1f)] private float _cost = 0.2f;
        [SerializeField] private float _cooldownSeconds = 60f;
        [Tooltip("Dangerous events are only armed in a spot; they start when Tomás walks into it.")]
        [SerializeField] private bool _dangerous;

        public HotelEventTuning()
        {
        }

        public HotelEventTuning(float threshold, float cost, float cooldownSeconds, bool dangerous)
        {
            _threshold = threshold;
            _cost = cost;
            _cooldownSeconds = cooldownSeconds;
            _dangerous = dangerous;
        }

        public float Threshold => _threshold;
        public float Cost => _cost;
        public float CooldownSeconds => _cooldownSeconds;
        public bool Dangerous => _dangerous;

        /// <summary>The director's starting numbers for each kind.</summary>
        public static HotelEventTuning DefaultFor(HotelEventKind kind) => kind switch
        {
            // Ambient events release little tension, so it keeps building towards the dangerous ones:
            // a wing sees about 8–12 events in 10 minutes, up to 3 dangerous (director's target).
            HotelEventKind.Bell => new HotelEventTuning(0.35f, 0.15f, 60f, false),
            HotelEventKind.Voices => new HotelEventTuning(0.35f, 0.15f, 60f, false),
            HotelEventKind.Mirror => new HotelEventTuning(0.45f, 0.15f, 90f, false),
            HotelEventKind.ChangingCorridor => new HotelEventTuning(0.5f, 0.2f, 120f, false),
            HotelEventKind.FoldingStair => new HotelEventTuning(0.6f, 0.5f, 75f, true),
            HotelEventKind.FearfulLift => new HotelEventTuning(0.7f, 0.5f, 120f, true),
            _ => new HotelEventTuning(1f, 0.9f, 600f, true) // collapsing room: scripted only
        };
    }
}
