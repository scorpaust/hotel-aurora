#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Tomás as the enemies perceive him (F3-01, codespec §5.17): how visible he is right now
    /// (hidden, crouched, in the light, running, lantern on) and the noise of his steps, which
    /// depends on walking or running and on the floor under him. Crouched steps make no noise.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerStealth : MonoBehaviour
    {
        [Header("Steps (radius in units)")]
        [SerializeField] private float _walkStride = 0.55f;
        [SerializeField] private float _runStride = 0.85f;
        [SerializeField] private float _walkNoiseRadius = 2f;
        [SerializeField] private float _runNoiseRadius = 5f;
        [Tooltip("No noise carries farther than this, whatever the floor.")]
        [SerializeField] private float _maxNoiseRadius = 8f;

        [Header("Sound")]
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip[] _walkSteps = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] _runSteps = System.Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] private float _walkVolume = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _runVolume = 0.9f;

        private PlayerController _player = null!;
        private LanternController? _lantern;
        private NoiseSystem? _noise;
        private FloorSurface? _floor;
        private int _litZones;
        private float _distanceSinceStep;
        private Vector2 _lastPosition;
        private int _stepIndex;

        public static PlayerStealth? Current { get; private set; }

        public float Visibility { get; private set; }
        public bool IsInLight => _litZones > 0;
        public bool IsLanternLit => _lantern != null && _lantern.IsLit;
        public LanternCone LanternCone => _lantern != null ? _lantern.Cone : default;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _lantern = GetComponent<LanternController>();
            _lastPosition = transform.position;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        private void Update()
        {
            // Getting into a hiding spot takes a moment: until then he is still standing there.
            var hidden = _player.HiddenIn != null && _player.HiddenIn.IsFullyInside;
            Visibility = StealthVisibility.Of(hidden, _player.IsCrouching, IsInLight, _player.IsRunning, IsLanternLit);
            TickSteps();
        }

        private void TickSteps()
        {
            Vector2 position = transform.position;
            var moved = (position - _lastPosition).magnitude;
            _lastPosition = position;

            // A warp (door, memory scene) is not a step.
            if (_player.IsHidden || _player.IsCrouching || !_player.IsMoving || moved > 1f)
            {
                _distanceSinceStep = 0f;
                return;
            }

            _distanceSinceStep += moved;
            if (_distanceSinceStep < (_player.IsRunning ? _runStride : _walkStride))
                return;

            _distanceSinceStep = 0f;
            Step(position);
        }

        private void Step(Vector2 position)
        {
            var running = _player.IsRunning;
            var multiplier = _floor != null ? _floor.NoiseMultiplier : 1f;
            var radius = Mathf.Min(_maxNoiseRadius, (running ? _runNoiseRadius : _walkNoiseRadius) * multiplier);
            var kind = running || (_floor != null && _floor.IsAlarming) ? NoiseKind.Loud : NoiseKind.Quiet;

            if (_noise == null && Services.TryGet<NoiseSystem>(out var noise))
                _noise = noise;
            _noise?.Emit(new Noise(position, radius, kind));

            var clips = _floor != null && _floor.Steps.Length > 0 ? _floor.Steps : running ? _runSteps : _walkSteps;
            if (_audio != null && clips.Length > 0)
            {
                _stepIndex = (_stepIndex + 1) % clips.Length;
                var volume = _floor != null && _floor.Steps.Length > 0 ? _floor.Volume : running ? _runVolume : _walkVolume;
                _audio.pitch = Random.Range(0.95f, 1.05f); // four recordings, never twice the same
                _audio.PlayOneShot(clips[_stepIndex], volume);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<LitZone>(out _))
                _litZones++;
            else if (other.TryGetComponent<FloorSurface>(out var floor))
                _floor = floor;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent<LitZone>(out _))
                _litZones = Mathf.Max(0, _litZones - 1);
            else if (other.TryGetComponent<FloorSurface>(out var floor) && floor == _floor)
                _floor = null;
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(AudioSource audio, AudioClip[] walkSteps, AudioClip[] runSteps)
        {
            _audio = audio;
            _walkSteps = walkSteps;
            _runSteps = runSteps;
        }
    }
}
