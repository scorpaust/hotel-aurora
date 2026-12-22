#nullable enable

using System;
using Aurora.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aurora.Gameplay
{
    /// <summary>
    /// The father's warning through the wiring (F3-03, codespec §5.19). Warm lamps along the safe
    /// way blink his signature — short, short, long (on 0.2 / off 0.2 / on 0.2 / off 0.2 / on 0.8 /
    /// pause 1.2 s, ≤ 2.5 Hz) — in a cascade, 0.4 s apart, in the direction to go: an arrow of
    /// light. The hotel's own lights are the opposite (cold, irregular, buzzing). The last lamp sits
    /// over a sparking socket beside the hidden tool. Reaching it marks the warning recognised (a
    /// flag that unlocks a father's note). With "reduce flashes" no lamp ever goes fully dark (60 %),
    /// but the rhythm stays recognisable. Content, never fired by the director.
    /// </summary>
    public sealed class ElectricalHint : MonoBehaviour
    {
        private static readonly float[] Pattern = { 0.2f, 0.2f, 0.2f, 0.2f, 0.8f, 1.2f }; // on, off, on, off, on, pause
        private const float Cycle = 2.8f;

        [SerializeField] private Light2D[] _lamps = Array.Empty<Light2D>();
        [SerializeField] private SpriteRenderer[] _lampSprites = Array.Empty<SpriteRenderer>();
        [SerializeField] private Sprite? _lampOff;
        [SerializeField] private Sprite? _lampOn;
        [SerializeField] private float _cascadeDelay = 0.4f;
        [Tooltip("Where the pattern plays (the room); outside it the lamps rest.")]
        [SerializeField] private Collider2D? _area;
        [Tooltip("Reaching this (the last lamp, over the socket) recognises the warning.")]
        [SerializeField] private Collider2D? _lastLamp;
        [SerializeField] private string _recognisedFlag = "pai.aviso.teste.reconhecido";
        [SerializeField] private string _firstSightFlag = "beatriz.luzes.vistas";
        [SerializeField] private string _firstSightLineKey = "beatriz.event.lights.01";

        [Header("Socket")]
        [SerializeField] private ParticleSystem? _sparks;
        [SerializeField] private float _sparkEvery = 2.5f;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _sparkClip;
        [SerializeField] private AudioClip? _clickClip;

        private float _time;
        private float _sparkTimer;
        private float[] _baseIntensity = Array.Empty<float>();
        private bool[] _wasOn = Array.Empty<bool>();

        public bool Recognised => Services.TryGet<IWorldFlagsService>(out var flags) && flags.GetFlag(_recognisedFlag) != 0;

        /// <summary>Whether a lamp is lit <paramref name="t"/> seconds into its own cycle (pure, for tests).</summary>
        public static bool IsOn(float t)
        {
            t = Mathf.Repeat(t, Cycle);
            var edge = 0f;
            for (var i = 0; i < Pattern.Length; i++)
            {
                edge += Pattern[i];
                if (t < edge)
                    return i % 2 == 0 && i < 5;
            }

            return false;
        }

        private void Awake()
        {
            _baseIntensity = new float[_lamps.Length];
            _wasOn = new bool[_lamps.Length];
            for (var i = 0; i < _lamps.Length; i++)
                _baseIntensity[i] = _lamps[i] != null ? _lamps[i].intensity : 1f;
        }

        private void Update()
        {
            var player = PlayerController.Current;
            var here = player != null && _area != null && _area.OverlapPoint(player.transform.position);
            if (!here)
            {
                Rest();
                return;
            }

            _time += Time.deltaTime;
            var dim = Services.TryGet<ISettingsService>(out var settings) && settings.ReduceFlashes ? 0.6f : 0f;
            for (var i = 0; i < _lamps.Length; i++)
            {
                var on = IsOn(_time - i * _cascadeDelay);
                if (_lamps[i] != null)
                    _lamps[i].intensity = _baseIntensity[i] * (on ? 1f : dim);
                if (i < _lampSprites.Length && _lampSprites[i] != null)
                    _lampSprites[i].sprite = on || dim > 0f ? _lampOn : _lampOff;
                if (on && !_wasOn[i] && i == 0 && _audio != null && _clickClip != null)
                    _audio.PlayOneShot(_clickClip, 0.4f);
                _wasOn[i] = on;
            }

            Spark();
            FirstSight();
            if (player != null && _lastLamp != null && _lastLamp.OverlapPoint(player.transform.position) &&
                Services.TryGet<IWorldFlagsService>(out var flags) && flags.GetFlag(_recognisedFlag) == 0)
                flags.SetFlag(_recognisedFlag, 1);
        }

        private void Spark()
        {
            _sparkTimer += Time.deltaTime;
            if (_sparkTimer < _sparkEvery)
                return;
            _sparkTimer = 0f;
            if (_sparks != null)
                _sparks.Emit(Services.TryGet<ISettingsService>(out var settings) && settings.ReduceFlashes ? 2 : 6);
            if (_audio != null && _sparkClip != null)
                _audio.PlayOneShot(_sparkClip, 0.7f);
        }

        private void FirstSight()
        {
            if (string.IsNullOrEmpty(_firstSightFlag) || !Services.TryGet<IWorldFlagsService>(out var flags) || flags.GetFlag(_firstSightFlag) != 0)
                return;
            if (_time < 3f)
                return; // let him see it a moment first
            flags.SetFlag(_firstSightFlag, 1);
            BeatrizController.Current?.Say(_firstSightLineKey);
        }

        private void Rest()
        {
            for (var i = 0; i < _lamps.Length; i++)
            {
                if (_lamps[i] != null)
                    _lamps[i].intensity = 0f;
                if (i < _lampSprites.Length && _lampSprites[i] != null)
                    _lampSprites[i].sprite = _lampOff;
            }
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(Light2D[] lamps, SpriteRenderer[] lampSprites, Sprite? off, Sprite? on, Collider2D area, Collider2D lastLamp, string recognisedFlag)
        {
            _lamps = lamps;
            _lampSprites = lampSprites;
            _lampOff = off;
            _lampOn = on;
            _area = area;
            _lastLamp = lastLamp;
            _recognisedFlag = recognisedFlag;
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureSocket(ParticleSystem? sparks, AudioSource? audio, AudioClip? spark, AudioClip? click)
        {
            _sparks = sparks;
            _audio = audio;
            _sparkClip = spark;
            _clickClip = click;
        }
    }
}
