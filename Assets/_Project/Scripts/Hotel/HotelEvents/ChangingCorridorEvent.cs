#nullable enable

using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// The corridor that changes (F3-03, harmless). A door Tomás has already been through (he knows
    /// where it led) switches to its other destination — only when it is off screen and he left it
    /// at least 3 s ago, so the swap is never seen. It sets a flag; the door is a RoomConnection
    /// whose condition is that flag (0 = the usual room, 1 = the other one), so it persists in the
    /// save. The other side always has a way back to a known room.
    /// </summary>
    public sealed class ChangingCorridorEvent : HotelEvent
    {
        [SerializeField] private string _flagKey = "hotel.corredor.teste.mudou";
        [Tooltip("The room the door normally leads to: having visited it means he knows the door.")]
        [SerializeField] private string _usualRoomId = string.Empty;
        [SerializeField] private float _minSecondsAway = 3f;
        [SerializeField] private float _awayDistance = 1.5f;
        [SerializeField] private float _offScreenMargin = 1f;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _settleClip;

        private Camera? _camera;
        private float _away;
        private string? _visitedKey;

        public override HotelEventKind DefaultKind => HotelEventKind.ChangingCorridor;
        public string FlagKey => _flagKey;

        public override bool CanTrigger
        {
            get
            {
                if (!Services.TryGet<IWorldFlagsService>(out var flags) || flags.GetFlag(_flagKey) != 0)
                    return false;
                if (!string.IsNullOrEmpty(_usualRoomId) && flags.GetFlag(_visitedKey ??= RoomFlags.Visited(_usualRoomId)) == 0)
                    return false;
                return _away >= _minSecondsAway && OffScreen();
            }
        }

        protected override void Update()
        {
            base.Update();
            var near = PlayerController.Current is { } player &&
                       Mathf.Abs(player.transform.position.x - transform.position.x) <= _awayDistance;
            _away = near ? 0f : _away + Time.deltaTime;
        }

        private bool OffScreen()
        {
            _camera = ActiveCameraResolver.Resolve(_camera);
            if (_camera == null)
                return false;
            var halfWidth = _camera.orthographicSize * _camera.aspect;
            return Mathf.Abs(transform.position.x - _camera.transform.position.x) > halfWidth + _offScreenMargin;
        }

        protected override void OnBegin()
        {
            if (Services.TryGet<IWorldFlagsService>(out var flags))
                flags.SetFlag(_flagKey, 1);
            if (_audio != null && _settleClip != null)
                _audio.PlayOneShot(_settleClip); // far away, a groan of beams: the building settling
            Finish();
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(string flagKey, string usualRoomId, AudioSource? audio, AudioClip? settle)
        {
            _flagKey = flagKey;
            _usualRoomId = usualRoomId;
            _audio = audio;
            _settleClip = settle;
        }
    }
}
