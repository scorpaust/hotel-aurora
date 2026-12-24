#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>
    /// Plays cutscenes, one at a time (F4-04): takes the game to GameState.Cutscene behind a short curtain, runs the
    /// Timeline and always gives control back, whether it ended, was skipped, broke or lost its scene. Watching
    /// and skipping leave the game exactly the same (CutsceneSignals). Registered by NarrativeBootstrap;
    /// CutscenePanel draws what it exposes.
    /// </summary>
    public sealed class CutscenePlayer : MonoBehaviour
    {
        public const float CurtainSeconds = 0.3f;

        /// <summary>A Timeline that has not ended by then never will.</summary>
        private const float Overtime = 5f;

        private enum Phase { Idle, Opening, Running }

        private readonly HoldToSkip _skip = new();
        private readonly CutsceneSignals _signals = new();
        private readonly CutsceneSounds _sounds = new();
        private readonly List<TimelineClip> _subtitles = new();
        private readonly List<TimelineClip> _fades = new();

        private Phase _phase;
        private CutsceneDefinition? _definition;
        private CutsceneDefinition? _afterDialogue;
        private DialogueRunner? _dialogue;
        private CutsceneStage? _stage;
        private bool _hasStage;
        private bool _isReplay;
        private PlayableDirector? _director;
        private PlayableDirector? _spareDirector;
        private IGameStateService? _gameState;
        private double _duration;
        private float _elapsed;
        private float _curtain;

        public bool IsPlaying => _phase != Phase.Idle;
        public CutsceneDefinition? Current => _definition;

        /// <summary>Seconds since the scene's own start (the curtain does not count).</summary>
        public float Elapsed => _elapsed;
        public float SkipProgress => IsPlaying ? _skip.Progress : 0f;

        /// <summary>Key of the line on screen now, or empty.</summary>
        public string SubtitleKey { get; private set; } = string.Empty;

        /// <summary>Who says it (SpeakerDefinition id), or empty.</summary>
        public string SubtitleSpeaker { get; private set; } = string.Empty;

        /// <summary>How black the screen is, 0–1; also the moment before and after a scene.</summary>
        public float Black { get; private set; }

        /// <summary>
        /// False, with a warning, if it cannot start: no Timeline, already seen, another one playing, or the game
        /// is not in Playing. <paramref name="again"/> is a replay: it ignores that it was
        /// already seen, and does not count as seeing it.
        /// </summary>
        public bool Play(CutsceneDefinition? definition, bool again = false)
        {
            if (Refusal(definition, again) is { } reason)
            {
                Debug.LogWarning($"[CutscenePlayer] '{(definition != null ? definition.Id : "null")}' not played: {reason}.");
                return false;
            }

            _gameState = Services.Get<IGameStateService>();
            _gameState.SetState(GameState.Cutscene);
            _gameState.StateChanged += OnStateChanged;
            _definition = definition;
            _isReplay = again;
            _phase = Phase.Opening;
            _elapsed = 0f;
            _skip.Reset();
            Prepare(definition!);
            return true;
        }

        /// <summary>For a conversation's effect: the scene waits for the conversation to end.</summary>
        public void PlayAfterDialogue(CutsceneDefinition definition)
        {
            if (!Services.TryGet<IGameStateService>(out var gameState) || gameState.CurrentState != GameState.Dialogue ||
                !Services.TryGet<DialogueRunner>(out var dialogue))
            {
                Play(definition);
                return;
            }

            if (_afterDialogue != null)
                Debug.LogWarning($"[CutscenePlayer] '{_afterDialogue.Id}' dropped: the same conversation also asked for '{definition.Id}'.");
            ForgetDialogue();
            _afterDialogue = definition;
            _dialogue = dialogue;
            dialogue.Ended += OnDialogueEnded;
        }

        private void OnDialogueEnded()
        {
            var next = _afterDialogue;
            ForgetDialogue();
            if (next != null && Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.Playing)
                Play(next);
        }

        private void ForgetDialogue()
        {
            if (_dialogue != null)
                _dialogue.Ended -= OnDialogueEnded;
            _dialogue = null;
            _afterDialogue = null;
        }

        private string? Refusal(CutsceneDefinition? definition, bool again)
        {
            if (definition == null)
                return "no definition";
            if (definition.Timeline == null)
                return "no Timeline";
            if (CutsceneStage.Find(definition.Id) == null && NeedsAStage(definition.Timeline))
                return "its stage is not in any loaded scene";
            if (IsPlaying)
                return $"'{_definition!.Id}' is playing";
            if (!Services.TryGet<IGameStateService>(out var gameState) || gameState.CurrentState != GameState.Playing)
                return "the game is not in Playing";
            if (Services.TryGet<ISaveService>(out var saves) && saves.IsRestoring)
                return "a save is loading";
            return !again && Services.TryGet<IWorldFlagsService>(out var flags) && definition.IsSpent(flags) ? "already seen" : null;
        }

        /// <summary>Pictures, sounds and signals reach nobody without the objects bound to them.</summary>
        private static bool NeedsAStage(TimelineAsset timeline)
        {
            foreach (var track in timeline.GetOutputTracks())
            {
                if (!track.mutedInHierarchy && !track.isEmpty && track is not (CutsceneSubtitleTrack or CutsceneFadeTrack))
                    return true;
            }

            return false;
        }

        private void Prepare(CutsceneDefinition definition)
        {
            _stage = CutsceneStage.Find(definition.Id);
            // The stage's own copy: in a build a definition from elsewhere brings another Timeline, whose tracks
            // are not the ones this director has bound (codespec.md §5.3).
            var timeline = _stage != null && _stage.Definition!.Timeline is { } own && own != null ? own : definition.Timeline!;
            _hasStage = _stage != null;
            _director = _stage != null ? _stage.Director : SpareDirector();
            _director.playableAsset = timeline;
            _director.extrapolationMode = DirectorWrapMode.Hold; // no frame of an undone set at the end
            _duration = timeline.duration;
            _signals.Collect(_director, timeline);
            _sounds.Collect(_director, timeline);
            _subtitles.Clear();
            _fades.Clear();
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track.mutedInHierarchy)
                    continue;
                if (track is CutsceneSubtitleTrack)
                    _subtitles.AddRange(track.GetClips());
                else if (track is CutsceneFadeTrack)
                    _fades.AddRange(track.GetClips());
            }
        }

        /// <summary>For a Timeline of lines and fades only.</summary>
        private PlayableDirector SpareDirector()
        {
            if (_spareDirector == null)
            {
                var go = new GameObject("CutsceneDirector");
                go.transform.SetParent(transform, false);
                _spareDirector = go.AddComponent<PlayableDirector>();
                _spareDirector.playOnAwake = false;
            }

            return _spareDirector;
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            _curtain = Mathf.MoveTowards(_curtain, _phase == Phase.Opening ? 1f : 0f, deltaTime / CurtainSeconds);
            if (IsPlaying)
                Advance(deltaTime);
            var fade = _phase == Phase.Running ? FadeAt(_director!.time) : 0f;
            Black = Mathf.Max(_curtain, fade);
        }

        private void Advance(float deltaTime)
        {
            // Its scene was unloaded or switched off: nothing left to watch.
            if (_director == null || (_hasStage && (_stage == null || !_stage.isActiveAndEnabled)))
            {
                Finish(completed: true);
                return;
            }

            if (Services.TryGet<IInputService>(out var input) && _skip.Tick(input.Cutscene.Skip.IsPressed(), deltaTime))
            {
                Finish(completed: true);
                return;
            }

            if (_phase == Phase.Opening)
            {
                if (_curtain >= 1f)
                    Raise();
                return;
            }

            _elapsed += deltaTime;
            var time = _director.time;
            if (_director.state != PlayState.Playing || time >= _duration - 0.001 || _elapsed > _duration + Overtime)
            {
                Finish(completed: true);
                return;
            }

            _sounds.Tick(time);
            ReadSubtitle(time);
        }

        /// <summary>The screen is black: change the set and start.</summary>
        private void Raise()
        {
            _phase = Phase.Running;
            if (_stage != null)
                _stage.ShowSet(true);
            _director!.time = 0;
            _director.Play();
        }

        private void ReadSubtitle(double time)
        {
            for (var i = 0; i < _subtitles.Count; i++)
            {
                if (time < _subtitles[i].start || time >= _subtitles[i].end || _subtitles[i].asset is not CutsceneSubtitleClip clip)
                    continue;
                SubtitleKey = clip.LineKey;
                SubtitleSpeaker = clip.SpeakerId;
                return;
            }

            SubtitleKey = string.Empty;
            SubtitleSpeaker = string.Empty;
        }

        private float FadeAt(double time)
        {
            var black = 0f;
            for (var i = 0; i < _fades.Count; i++)
            {
                var clip = _fades[i];
                if (time >= clip.start && time <= clip.end)
                    black = Mathf.Max(black, clip.EvaluateMixIn(time) * clip.EvaluateMixOut(time));
            }

            return black;
        }

        /// <summary>Something else took the game out of the scene (a load, the menu): drop it, effects and all.</summary>
        private void OnStateChanged(GameState state)
        {
            if (state != GameState.Cutscene)
                Finish(completed: false);
        }

        private void Finish(bool completed)
        {
            if (!IsPlaying)
                return;

            var gameState = _gameState!;
            gameState.StateChanged -= OnStateChanged;
            if (completed)
            {
                if (!_isReplay && _definition!.PlaysOnce && Services.TryGet<IWorldFlagsService>(out var flags))
                    flags.SetFlag(_definition.SeenFlag, 1);
                _signals.DeliverMissing();
            }

            var stage = _stage;
            _phase = Phase.Idle;
            _definition = null;
            SubtitleKey = string.Empty;
            SubtitleSpeaker = string.Empty;
            _curtain = completed ? 1f : 0f;
            Black = _curtain;
            _sounds.Stop();
            if (_director != null)
                _director.Stop();
            if (_stage != null)
                _stage.ShowSet(false);
            _director = null;
            _stage = null;
            if (gameState.CurrentState == GameState.Cutscene)
                gameState.SetState(GameState.Playing);
            if (completed && stage != null)
                stage.RaiseEnded();
        }

        private void OnDisable()
        {
            ForgetDialogue();
            Finish(completed: false);
        }
    }
}
