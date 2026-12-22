#nullable enable

using System;
using System.Threading;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// The room that comes apart (F3-03, scripted, once per room). When Tomás finds the way out
    /// (a flag: the room key picked up, a passage revealed), the sound drops away, the structure
    /// groans and dust falls, Beatriz points to the door, and at 1 s the chase starts: the collapse
    /// front is the chaser (F3-02's ChaseSequence and rubber band, no body — floor falling behind
    /// it). Nothing falls ahead of him except an announced obstacle. Won: the room is marked undone
    /// and its door leads elsewhere from then on. It never comes apart twice.
    /// </summary>
    public sealed class CollapsingRoomEvent : HotelEvent
    {
        [SerializeField] private string _triggerFlag = string.Empty;
        [SerializeField] private string _doneFlag = "quarto.teste.desfeito";
        [SerializeField] private ChaseSequence? _chase;
        [SerializeField] private ParticleSystem? _dust;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _collapseClip;
        [SerializeField] private string[] _warningKeys = { "beatriz.event.room.01", "beatriz.event.room.02" };
        [SerializeField] private Vector2 _exitDirection = Vector2.right;
        [Tooltip("The thing that triggers it (the room key): hidden once taken.")]
        [SerializeField] private GameObject? _objective;

        private bool _chaseStarted;
        private float _retryAt;

        public override HotelEventKind DefaultKind => HotelEventKind.CollapsingRoom;
        public override bool Scripted => true;
        public override bool CanTrigger => false; // never picked by the director

        protected override void Update()
        {
            base.Update();
            if (IsRunning)
            {
                if (_chase != null && _chase.IsDone)
                {
                    if (Services.TryGet<IWorldFlagsService>(out var flags))
                        flags.SetFlag(_doneFlag, 1);
                    _chaseStarted = false;
                    Finish();
                }
                else if (_chaseStarted && _chase != null && !_chase.IsRunning && !_chase.IsCaught)
                {
                    // Something else stood the chase down (a load): the room may come apart again.
                    _chaseStarted = false;
                    Finish();
                }

                return;
            }

            if (string.IsNullOrEmpty(_triggerFlag) || !Services.TryGet<IWorldFlagsService>(out var world))
                return;
            if (_objective != null && _objective.activeSelf && world.GetFlag(_triggerFlag) != 0)
                _objective.SetActive(false);
            if (world.GetFlag(_triggerFlag) == 0 || world.GetFlag(_doneFlag) != 0 || Time.time < _retryAt)
                return;
            // Never while hidden (the chase could not start) and never mid-conversation or memory.
            if (WorldAllowsStart() && PlayerController.Current is { IsHidden: false })
                Begin();
        }

        protected override void OnBegin()
        {
            if (Services.TryGet<IHotelDirector>(out var director))
                director.RecordScripted(Kind, Tuning);
            _ = RunAsync(destroyCancellationToken);
        }

        private async Awaitable RunAsync(CancellationToken token)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(0.3f, token);
                if (_audio != null && _collapseClip != null)
                    _audio.PlayOneShot(_collapseClip);
                if (_dust != null)
                    _dust.Play();
                ShakeCamera(0.15f, 1.5f);
                await Awaitable.WaitForSecondsAsync(0.2f, token);
                WarnFirstTimes(_warningKeys, "hotel.aviso.quarto");
                BeatrizController.Current?.SetEscapeDirection(_exitDirection);
                await Awaitable.WaitForSecondsAsync(0.5f, token);
                var stillDue = Services.TryGet<IWorldFlagsService>(out var flags) &&
                               flags.GetFlag(_triggerFlag) != 0 && flags.GetFlag(_doneFlag) == 0;
                _chaseStarted = stillDue && _chase != null && _chase.StartNow();
                if (!_chaseStarted)
                {
                    _retryAt = Time.time + 5f; // could not start (a load, hidden): try again later, never in a loop
                    Finish();
                }
            }
            catch (OperationCanceledException)
            {
                Finish();
            }
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureObjective(GameObject objective) => _objective = objective;

        /// <summary>Editor tooling only.</summary>
        public void Configure(string triggerFlag, string doneFlag, ChaseSequence chase, ParticleSystem? dust, AudioSource? audio, AudioClip? collapse)
        {
            _triggerFlag = triggerFlag;
            _doneFlag = doneFlag;
            _chase = chase;
            _dust = dust;
            _audio = audio;
            _collapseClip = collapse;
        }
    }
}
