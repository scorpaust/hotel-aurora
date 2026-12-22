#nullable enable

using System;
using System.Threading;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// The reception bell, or a whisper that almost says his name (F3-03, harmless). The bell rings
    /// from the desk's side (or off screen), and every other time rings again 2–4 s later. The
    /// whisper comes from the side opposite to where he is going; every other time Beatriz says it
    /// was not her. Never a noise for enemies: nobody reacts, and it is never mistaken for steps.
    /// </summary>
    public sealed class BellVoicesEvent : HotelEvent
    {
        [SerializeField] private bool _voices;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();
        [Tooltip("The bell's desk; empty = from off screen.")]
        [SerializeField] private Transform? _source;
        [SerializeField] private string _whisperLineKey = "beatriz.event.whisper.01";

        private int _times;

        public override HotelEventKind DefaultKind => _voices ? HotelEventKind.Voices : HotelEventKind.Bell;

        protected override void OnBegin() => _ = RunAsync(destroyCancellationToken);

        private async Awaitable RunAsync(CancellationToken token)
        {
            _times++;
            try
            {
                if (_audio == null || _clips.Length == 0 || PlayerController.Current is not { } player)
                    return;

                var playerX = player.transform.position.x;
                var side = _voices
                    ? (player.FacingRight ? -1f : 1f) // behind him
                    : _source != null ? Mathf.Sign(_source.position.x - playerX) : 1f;
                _audio.panStereo = 0.7f * side;
                var clip = _clips[(_times - 1) % _clips.Length];
                _audio.PlayOneShot(clip);
                await Awaitable.WaitForSecondsAsync(clip.length, token);

                if (!_voices && _times % 2 == 0)
                {
                    await Awaitable.WaitForSecondsAsync(2f, token);
                    _audio.PlayOneShot(clip);
                    await Awaitable.WaitForSecondsAsync(clip.length, token);
                }
                else if (_voices && _times % 2 == 1)
                {
                    await Awaitable.WaitForSecondsAsync(3f, token);
                    BeatrizController.Current?.Say(_whisperLineKey);
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                Finish();
            }
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(bool voices, AudioSource audio, AudioClip[] clips, Transform? source)
        {
            _voices = voices;
            _audio = audio;
            _clips = clips;
            _source = source;
        }
    }
}
