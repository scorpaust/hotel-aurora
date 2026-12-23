#nullable enable

using System;
using Aurora.Core;
using UnityEngine;

namespace Aurora.UI
{
    /// <summary>The menus' small sounds (F4-01), in Boot. Direct clips until IAudioService (F4-03).</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class MenuSounds : MonoBehaviour
    {
        [SerializeField] private AudioClip[] _move = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip? _confirm;
        [SerializeField] private AudioClip? _back;
        [SerializeField] private AudioClip? _tab;
        [SerializeField, Range(0f, 1f)] private float _moveVolume = 0.25f;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.45f;

        private AudioSource _source = null!;
        private int _nextMove;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.ignoreListenerPause = true;
        }

        private void Start() => Services.Register(this);

        private void OnDestroy() => Services.Unregister(this);

        public static void PlayMove() => Find()?.MoveClip();
        public static void PlayConfirm() => Find()?.Play(s => s._confirm);
        public static void PlayBack() => Find()?.Play(s => s._back);
        public static void PlayTab() => Find()?.Play(s => s._tab);

        private static MenuSounds? Find() => Services.TryGet<MenuSounds>(out var sounds) ? sounds : null;

        private void MoveClip()
        {
            if (_move.Length == 0)
                return;
            _source.PlayOneShot(_move[_nextMove], _moveVolume);
            _nextMove = (_nextMove + 1) % _move.Length;
        }

        private void Play(Func<MenuSounds, AudioClip?> pick)
        {
            if (pick(this) is { } clip && clip != null)
                _source.PlayOneShot(clip, _volume);
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(AudioClip[] move, AudioClip? confirm, AudioClip? back, AudioClip? tab)
        {
            _move = move;
            _confirm = confirm;
            _back = back;
            _tab = tab;
        }
    }
}
