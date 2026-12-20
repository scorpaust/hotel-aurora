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
        private float _roomSize;
        private float _zoom = 1f;
        private float _targetZoom = 1f;
        private Vector2 _offset;
        private Vector2 _targetOffset;
        private Vector3 _baseOffset;
        private bool _focused;

        private void Awake()
        {
            if (_camera != null)
                _defaultSize = _roomSize = _camera.Lens.OrthographicSize;
            if (_composer != null)
                _baseOffset = _composer.TargetOffset;
        }

        private void Start() => Services.Register<ICameraDirector>(this);

        /// <summary>0 = the camera's own size.</summary>
        public void SetRoomSize(float orthographicSize) => _roomSize = orthographicSize > 0f ? orthographicSize : _defaultSize;

        public void SetFocus(float zoom, Vector2 offset)
        {
            _focused = true;
            _targetZoom = zoom;
            _targetOffset = offset;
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

            var lens = _camera.Lens;
            lens.OrthographicSize = Mathf.MoveTowards(lens.OrthographicSize, _roomSize * _zoom, step * _roomSize);
            _camera.Lens = lens;
            if (_composer != null)
                _composer.TargetOffset = _baseOffset + (Vector3)_offset;
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(CinemachineCamera camera, CinemachinePositionComposer composer)
        {
            _camera = camera;
            _composer = composer;
        }
    }
}
