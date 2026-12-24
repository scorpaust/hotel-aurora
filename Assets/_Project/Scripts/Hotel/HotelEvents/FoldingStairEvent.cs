#nullable enable

using System;
using System.Threading;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// The stair that folds (F3-03): armed by the director, it starts when Tomás is mid-climb and
    /// an end is near enough to reach in time. Groan and dust, the steps tilt from 10° to 35° over
    /// 1.5 s; still on it then, he slides to the bottom (noisy, a short stagger) — never caught.
    /// The stair comes back 4 s later.
    /// </summary>
    public sealed class FoldingStairEvent : HotelEvent
    {
        [SerializeField] private StairZone? _stair;
        [SerializeField] private Transform[] _steps = Array.Empty<Transform>();
        [SerializeField] private float _foldSeconds = 1.5f;
        [SerializeField] private float _restoreSeconds = 4f;
        [SerializeField] private float _slideSpeed = 6f;
        [SerializeField] private float _staggerSeconds = 0.6f;
        [Tooltip("Only starts if Tomás can reach an end in time: nearest end at most this far (units).")]
        [SerializeField] private float _maxDistanceToEnd = 2f;
        [Tooltip("Never armed with an enemy this close to the bottom: no sliding into its arms.")]
        [SerializeField] private float _enemyClearance = 4f;
        [SerializeField] private ParticleSystem? _dust;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _foldClip;
        [SerializeField] private AudioClip? _slideClip;
        [SerializeField] private string[] _warningKeys = { "beatriz.event.stairs.01", "beatriz.event.stairs.02" };

        public override HotelEventKind DefaultKind => HotelEventKind.FoldingStair;
        public bool SlidHim { get; private set; }

        public override bool CanTrigger => _stair != null;

        protected override bool ShouldStartWhileArmed()
        {
            if (_stair == null || PlayerController.Current is not { } player || player.ClimbingStair != _stair)
                return false;
            var progress = player.StairProgress;
            if (progress < 0.2f || progress > 0.8f)
                return false;
            var toEnd = Mathf.Min(progress, 1f - progress) * _stair.Length;
            return toEnd <= _maxDistanceToEnd && !EnemyNear(_stair.Bottom);
        }

        private bool EnemyNear(Vector2 point)
        {
            var enemies = StealthEnemy.All;
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy != null && ((Vector2)enemy.transform.position - point).sqrMagnitude <= _enemyClearance * _enemyClearance)
                    return true;
            }

            return false;
        }

        protected override void OnBegin() => _ = RunAsync(destroyCancellationToken);

        private async Awaitable RunAsync(CancellationToken token)
        {
            SlidHim = false;
            HotelCaught.Vibrate(VibrationKind.FoldingStair);
            WarnFirstTimes(_warningKeys, "hotel.aviso.escada");
            if (_audio != null && _foldClip != null)
                _audio.PlayOneShot(_foldClip);
            if (_dust != null)
                _dust.Play();

            try
            {
                for (var t = 0f; t < _foldSeconds; t += Time.deltaTime)
                {
                    Tilt(Mathf.Lerp(10f, 35f, t / _foldSeconds));
                    await Awaitable.NextFrameAsync(token);
                }

                Tilt(35f);
                if (PlayerController.Current is { } player && player.ClimbingStair == _stair && _stair != null)
                {
                    SlidHim = true;
                    player.SlideDownStairs(_slideSpeed, _staggerSeconds);
                    if (_audio != null && _slideClip != null)
                        _audio.PlayOneShot(_slideClip);
                    if (Services.TryGet<NoiseSystem>(out var noise))
                        noise.Emit(new Noise(_stair.Bottom, 6f, NoiseKind.Loud));
                }

                await Awaitable.WaitForSecondsAsync(_restoreSeconds, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                Tilt(0f);
                Finish();
            }
        }

        private void Tilt(float degrees)
        {
            foreach (var step in _steps)
            {
                if (step != null)
                    step.localRotation = Quaternion.Euler(0f, 0f, -degrees);
            }
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(StairZone stair, Transform[] steps, ParticleSystem? dust, AudioSource? audio, AudioClip? fold, AudioClip? slide)
        {
            _stair = stair;
            _steps = steps;
            _dust = dust;
            _audio = audio;
            _foldClip = fold;
            _slideClip = slide;
        }
    }
}
