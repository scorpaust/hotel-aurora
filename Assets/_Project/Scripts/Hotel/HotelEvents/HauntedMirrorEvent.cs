#nullable enable

using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// The mirror out of step (F3-03, harmless). While Tomás stands in front, the reflection copies
    /// him (his own sprite, mirrored, behind the glass's mask). When the director picks it: 2 s in
    /// step, then a delay that grows to 0.4 s; when he stops (or at 6 s) the reflection keeps
    /// walking half a second more, stops and stares for 3 s, then snaps back into step with a hum.
    /// A solution mirror is scripted: whoever stands still 1.5 s in front of it sees the past
    /// (sepia) behind the glass.
    /// </summary>
    public sealed class HauntedMirrorEvent : HotelEvent
    {
        private const int BufferSize = 256; // 0.4 s even above 600 fps

        private struct Pose
        {
            public float Time;
            public float X;
            public Sprite? Sprite;
            public bool FlipX;
        }

        [SerializeField] private Collider2D? _front;
        [SerializeField] private SpriteRenderer? _reflection;
        [Tooltip("Solution mirror: shows this past layer to whoever stands still in front of it.")]
        [SerializeField] private GameObject? _solutionPast;
        [SerializeField] private float _solutionHoldSeconds = 1.5f;
        [SerializeField] private float _maxDelay = 0.4f;
        [Tooltip("How much of Tomás's walk shows across the glass (a narrow mirror seen at an angle).")]
        [SerializeField] private float _glassSpan = 0.15f;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _desyncClip;

        private readonly Pose[] _poses = new Pose[BufferSize];
        private int _head;
        private SpriteRenderer? _playerSprite;
        private float _runTime;
        private float _stillTime;
        private float _walkOnTime;
        private float _stareTime;
        private float _lastX;
        private float _walkVelocity;

        public override HotelEventKind DefaultKind => HotelEventKind.Mirror;
        public override bool Scripted => _solutionPast != null || base.Scripted;
        public override bool CanTrigger => _solutionPast == null && PlayerInside(_front);
        public bool IsStaring => _stareTime > 0f;
        public bool ShowsSolution => _solutionPast != null && _solutionPast.activeSelf;

        protected override void OnBegin()
        {
            _runTime = 0f;
            _stillTime = 0f;
            _walkOnTime = 0f;
            _stareTime = 0f;
            if (_audio != null && _desyncClip != null)
                _audio.PlayOneShot(_desyncClip);
        }

        protected override void Update()
        {
            base.Update();
            var player = PlayerController.Current;
            var inFront = player != null && PlayerInside(_front);
            if (_reflection != null)
                _reflection.enabled = inFront || IsRunning;
            if (player == null)
                return;

            if (_playerSprite == null)
                _playerSprite = player.GetComponentInChildren<SpriteRenderer>();
            Record(player);

            if (_solutionPast != null)
            {
                _stillTime = inFront && !player.IsMoving ? _stillTime + Time.deltaTime : 0f;
                _solutionPast.SetActive(_stillTime >= _solutionHoldSeconds);
            }

            if (IsRunning)
                Desync(player);
            else if (inFront)
                Show(Sample(0f));
        }

        private void Desync(PlayerController player)
        {
            var dt = Time.deltaTime;
            _runTime += dt;
            if (_stareTime > 0f)
            {
                _stareTime -= dt;
                if (_stareTime <= 0f)
                    Finish(); // snaps back into step
                return;
            }

            if (_walkOnTime > 0f)
            {
                // It keeps walking after he stopped.
                _walkOnTime -= dt;
                _lastX += _walkVelocity * dt;
                Place(_lastX);
                if (_walkOnTime <= 0f)
                    _stareTime = 3f;
                return;
            }

            var delay = _runTime < 2f ? 0f : Mathf.Lerp(0f, _maxDelay, Mathf.InverseLerp(2f, 4f, _runTime));
            var pose = Sample(delay);
            Show(pose);
            _stillTime = player.IsMoving ? 0f : _stillTime + dt;
            if (_runTime >= 2f && (_stillTime >= 1f || _runTime >= 6f))
            {
                _walkVelocity = (Sample(0f).X - Sample(0.1f).X) / 0.1f;
                if (Mathf.Abs(_walkVelocity) < 0.5f)
                    _walkVelocity = (pose.FlipX ? -1f : 1f) * 1.2f;
                _walkOnTime = 0.5f;
            }
        }

        private void Record(PlayerController player)
        {
            _head = (_head + 1) % BufferSize;
            _poses[_head] = new Pose
            {
                Time = Time.time,
                X = player.transform.position.x,
                Sprite = _playerSprite != null ? _playerSprite.sprite : null,
                FlipX = _playerSprite != null && _playerSprite.flipX
            };
        }

        private Pose Sample(float delay)
        {
            var target = Time.time - delay;
            for (var i = 0; i < BufferSize; i++)
            {
                var pose = _poses[(_head - i + BufferSize) % BufferSize];
                if (pose.Time <= target)
                    return pose;
            }

            return _poses[(_head + 1) % BufferSize]; // the oldest it has
        }

        private void Show(in Pose pose)
        {
            if (_reflection == null)
                return;
            _lastX = pose.X;
            _reflection.sprite = pose.Sprite;
            _reflection.flipX = !pose.FlipX; // a mirror: facing back at him
            Place(pose.X);
        }

        /// <summary>Mirrored across the glass and compressed into it, so it is never hidden behind him.</summary>
        private void Place(float playerX)
        {
            if (_reflection == null)
                return;
            var centre = transform.position.x;
            var p = _reflection.transform.position;
            _reflection.transform.position = new Vector3(centre + (centre - playerX) * _glassSpan, p.y, p.z);
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(Collider2D front, SpriteRenderer reflection, GameObject? solutionPast, AudioSource? audio, AudioClip? desync)
        {
            _front = front;
            _reflection = reflection;
            _solutionPast = solutionPast;
            _audio = audio;
            _desyncClip = desync;
        }
    }
}
