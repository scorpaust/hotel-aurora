#nullable enable

using Aurora.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// ICameraDirector over the room camera (F3-01): each room can set how wide the camera is
    /// (stealth rooms are wider, so nobody is seen from off screen), and a hiding spot frames
    /// tighter and peeks to the sides. Eases in 0.35 s and out 0.25 s.
    /// </summary>
    public sealed class CameraDirector : MonoBehaviour, ICameraDirector
    {
        [SerializeField] private CinemachineCamera? _camera;
        [SerializeField] private CinemachinePositionComposer? _composer;
        [SerializeField] private float _easeInSeconds = 0.35f;
        [SerializeField] private float _easeOutSeconds = 0.25f;

        private float _defaultSize;
        private float _minHalfWidth;
        private CinemachineConfiner2D? _confiner;
        private float _lastSize;
        private float _zoom = 1f;
        private float _targetZoom = 1f;
        private Vector2 _offset;
        private Vector2 _targetOffset;
        private Vector3 _baseOffset;
        private bool _focused;
        private float _shakeAmplitude;
        private float _shakeSeconds;
        private float _shakeRemaining;

        private void Awake()
        {
            if (_camera != null)
            {
                _defaultSize = _camera.Lens.OrthographicSize;
                _confiner = _camera.GetComponent<CinemachineConfiner2D>();
            }
            if (_composer != null)
                _baseOffset = _composer.TargetOffset;
        }

        private void Start() => Services.Register<ICameraDirector>(this);

        private void OnDestroy() => Services.Unregister<ICameraDirector>(this);

        public void SetRoomMinHalfWidth(float halfWidth) => _minHalfWidth = Mathf.Max(0f, halfWidth);

        private float RoomSize()
        {
            if (_minHalfWidth <= 0f)
                return _defaultSize;
            var output = ActiveCameraResolver.Resolve(null);
            var aspect = output != null && output.aspect > 0f ? output.aspect : 16f / 9f;
            return Mathf.Max(_defaultSize, _minHalfWidth / aspect);
        }

        public void SetFocus(float zoom, Vector2 offset)
        {
            _focused = true;
            _targetZoom = zoom;
            _targetOffset = offset;
        }

        public void Shake(float amplitude, float seconds)
        {
            _shakeAmplitude = Mathf.Max(_shakeRemaining > 0f ? _shakeAmplitude : 0f, amplitude);
            _shakeSeconds = Mathf.Max(0.01f, seconds);
            _shakeRemaining = _shakeSeconds;
        }

        public void ClearFocus()
        {
            _focused = false;
            _targetZoom = 1f;
            _targetOffset = Vector2.zero;
        }

        private void LateUpdate()
        {
            if (_camera == null)
                return;

            var seconds = _focused ? _easeInSeconds : _easeOutSeconds;
            var step = seconds > 0f ? Time.deltaTime / seconds : 1f;
            _zoom = Mathf.MoveTowards(_zoom, _targetZoom, step);
            _offset = Vector2.MoveTowards(_offset, _targetOffset, step * 2f);

            var roomSize = RoomSize();
            var lens = _camera.Lens;
            lens.OrthographicSize = Mathf.MoveTowards(lens.OrthographicSize, roomSize * _zoom, step * roomSize);
            _camera.Lens = lens;
            // The confiner caches the lens: tell it when the size changed (Cinemachine docs).
            if (_confiner != null && !Mathf.Approximately(lens.OrthographicSize, _lastSize))
                _confiner.InvalidateLensCache();
            _lastSize = lens.OrthographicSize;
            var shake = Vector2.zero;
            if (_shakeRemaining > 0f)
            {
                _shakeRemaining -= Time.deltaTime;
                var fade = Mathf.Clamp01(_shakeRemaining / _shakeSeconds);
                var t = Time.time;
                shake = new Vector2(Mathf.Sin(t * 37f), Mathf.Sin(t * 29f + 1.3f)) * (_shakeAmplitude * fade);
            }

            if (_composer != null)
                _composer.TargetOffset = _baseOffset + (Vector3)(_offset + shake);
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(CinemachineCamera camera, CinemachinePositionComposer composer)
        {
            _camera = camera;
            _composer = composer;
        }
    }
}
