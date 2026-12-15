#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Beatriz (F2-02): floats behind Tomás on a soft spring, through walls; shows a HintPoint
    /// when called; slips through GhostPassages; turns solid for a moment when the focused
    /// lantern hits her; keeps ahead and points the way out during a chase. She has no collider
    /// and never takes part in physics. Looks (opacity, pose, sparks) are in BeatrizVisual.
    /// </summary>
    [RequireComponent(typeof(BeatrizVisual))]
    public sealed class BeatrizController : MonoBehaviour
    {
        public enum Activity
        {
            Following,
            ShowingHint,
            EnteringPassage,
            BehindWall
        }

        public const string FirstLightFlag = "beatriz.lanterna.primeira";
        public const string SpeakerId = "beatriz";

        private const int JokePriority = 1;
        private const int HintPriority = 6; // above Tomás's own comments
        private const int WarningPriority = 10;
        private const float ArrivedDistance = 0.12f;

        [Header("Following")]
        [Tooltip("From Tomás: x behind him, y up.")]
        [SerializeField] private Vector2 _followOffset = new(0.5f, 0.2f);
        [SerializeField] private float _smoothTime = 0.35f;
        [Tooltip("Used while she is in the beam, to get out of it quickly.")]
        [SerializeField] private float _beamSmoothTime = 0.12f;
        [SerializeField] private float _teleportDistance = 6f;
        [Tooltip("How far Tomás walks after turning round before she goes behind him again. Until then she stays where she was, so he can face her.")]
        [SerializeField] private float _sideSwitchDistance = 0.9f;

        [Header("Chase")]
        [Tooltip("From Tomás: x towards the way out, y up.")]
        [SerializeField] private Vector2 _chaseOffset = new(1.3f, 0.7f);

        [Header("Hints")]
        [SerializeField] private float _hintCooldown = 20f;
        [SerializeField] private Vector2 _hintOffset = new(-0.45f, 0.35f);
        [Tooltip("Once at the hint, how long she keeps showing it.")]
        [SerializeField] private float _hintStaySeconds = 3.5f;
        [Tooltip("She never gets further ahead than this: she leads, always in sight, instead of vanishing off screen.")]
        [SerializeField] private float _hintLeadDistance = 2.2f;
        [Tooltip("Gives up leading if Tomás does not follow.")]
        [SerializeField] private float _hintLeadSeconds = 8f;
        [Tooltip("She speaks after this long even if she has not arrived yet.")]
        [SerializeField] private float _hintTravelTimeout = 2.5f;
        [SerializeField] private string _noHintLineKey = "beatriz.dica.nada";

        [Header("Ghost passage")]
        [SerializeField] private float _behindWallSeconds = 0.8f;

        [Header("Lantern")]
        [Tooltip("Focused light must stay on her this long to count.")]
        [SerializeField] private float _litSecondsToReact = 0.12f;
        [SerializeField] private float _humanSeconds = 2.5f;
        [Tooltip("How long she stands in the focused light before getting out of the way again.")]
        [SerializeField] private float _poseSeconds = 2.5f;
        [Tooltip("Without focus for this long, she is willing to pose again.")]
        [SerializeField] private float _poseRecoverSeconds = 3f;
        [SerializeField] private float _poseDistance = 0.75f;
        [SerializeField] private float _lightLineCooldown = 45f;
        [Tooltip("The first time ever: a short conversation.")]
        [SerializeField] private DialogueGraph? _firstLightDialogue;
        [SerializeField] private string[] _lightLineKeys = System.Array.Empty<string>();

        private readonly List<HintSelector.Candidate> _candidates = new();

        private BeatrizVisual _visual = null!;
        private HintCalls _hintCalls = null!;
        private IInputService? _input;
        private LanternController? _lantern;
        private PlayerController? _lanternOwner;

        private Vector2 _velocity;
        private Vector2 _destination;
        private Vector2 _hint;
        private float _activityTime;
        private string _pendingHintLine = string.Empty;
        private GhostPassage? _passage;
        private float _litTime;
        private float _humanRemaining;
        private float _lightLineRemaining;
        private int _nextLightLine;
        private Vector2? _escapeDirection;
        private float _side = -1f; // world side of Tomás she floats on: -1 left, 1 right
        private bool _wasFacingRight = true;
        private float _turnedAtX;
        private float _posed;
        private float _sinceFocus;

        /// <summary>The one Beatriz in play, like PlayerController.Current.</summary>
        public static BeatrizController? Current { get; private set; }

        public Activity CurrentActivity { get; private set; }

        /// <summary>0 = herself, 1 = gone. Set by the ending (F6-06); from halfway on she stops joking.</summary>
        public float Fading01 { get; set; }

        public bool IsHuman => _humanRemaining > 0f;
        public bool CanBeAsked => CurrentActivity == Activity.Following && Fading01 < 1f;

        /// <summary>How long she has been standing in the beam without a break (spec: never over 0.5 s).</summary>
        public float SecondsInBeam { get; private set; }

        private void Awake()
        {
            _visual = GetComponent<BeatrizVisual>();
            _hintCalls = new HintCalls(_hintCooldown);
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        private void Update()
        {
            // SmoothDamp divides by the frame time, which is zero while the game is paused.
            var deltaTime = Time.deltaTime;
            var player = PlayerController.Current;
            if (deltaTime <= 0f || player == null)
                return;

            var state = Services.TryGet<IGameStateService>(out var gameState) ? gameState.CurrentState : GameState.Playing;
            var chasing = state == GameState.Chase;

            BindLantern(player);
            TickSide(player);
            _activityTime += deltaTime;
            _hintCalls.Tick(deltaTime);
            _lightLineRemaining -= deltaTime;

            // A chase or a change of room takes her off whatever she was doing.
            if ((chasing && CurrentActivity == Activity.ShowingHint) || state == GameState.Transition)
            {
                _passage = null;
                _pendingHintLine = string.Empty;
                SetActivity(Activity.Following);
            }

            if (state == GameState.Playing)
                HandleCall(player);

            TickActivity(player, chasing);
            Move(player, deltaTime);
            TickLantern(deltaTime, state);
            UpdateVisual(player, chasing, deltaTime);
        }

        /// <summary>
        /// Says a line in a balloon. False if she keeps quiet: no jokes during a chase or once
        /// she is half gone, and nothing at all when she is.
        /// </summary>
        public bool Say(string lineKey, bool isWarning = false) =>
            Say(lineKey, isWarning ? WarningPriority : JokePriority, isWarning);

        /// <summary>Sends her through; she opens the passage from the other side and comes back.</summary>
        public void GoThrough(GhostPassage passage)
        {
            if (!CanBeAsked)
                return;

            _passage = passage;
            _destination = passage.Entrance;
            SetActivity(Activity.EnteringPassage);
        }

        /// <summary>Where to run in the current chase (F3-02). Null = the way Tomás is facing.</summary>
        public void SetEscapeDirection(Vector2? direction) => _escapeDirection = direction;

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(DialogueGraph? firstLightDialogue, string[] lightLineKeys)
        {
            _firstLightDialogue = firstLightDialogue;
            _lightLineKeys = lightLineKeys;
        }

        private bool Say(string lineKey, int priority, bool allowedInChase)
        {
            if (Fading01 >= 1f || (Fading01 >= 0.5f && priority <= JokePriority) ||
                !Services.TryGet<AmbientLineQueue>(out var queue))
                return false;

            if (!allowedInChase && Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.Chase)
                return false;

            queue.Enqueue(new AmbientLine(SpeakerId, lineKey, priority, allowedInChase ? 1.5f : 3.5f));
            return true;
        }

        private void HandleCall(PlayerController player)
        {
            if (_input == null && Services.TryGet<IInputService>(out var input))
                _input = input;

            if (_input == null || !_input.Gameplay.CallBeatriz.WasPressedThisFrame() || !CanBeAsked)
                return;

            var roomId = FindRoomId(player.transform.position);
            if (!_hintCalls.TryCall(roomId, out var isExplicit))
                return;

            var hint = FindHint(player.transform.position, roomId);
            if (hint == null)
            {
                Say(_noHintLineKey, HintPriority, false);
                return;
            }

            _pendingHintLine = hint.GetLineKey(isExplicit);
            _hint = hint.transform.position;
            _destination = LeadTowardsHint(player);
            SetActivity(Activity.ShowingHint);
        }

        private HintPoint? FindHint(Vector2 from, string roomId)
        {
            if (!Services.TryGet<IWorldFlagsService>(out var flags))
                return null;

            Services.TryGet<IInventoryService>(out var inventory);
            var rules = new DialogueRules(flags, inventory);

            _candidates.Clear();
            foreach (var point in HintPoint.All)
            {
                Vector2 position = point.transform.position;
                _candidates.Add(new HintSelector.Candidate(FindRoomId(position), point.Priority,
                    rules.AllHold(point.Conditions), Vector2.Distance(from, position)));
            }

            var best = HintSelector.SelectBest(_candidates, roomId);
            return best >= 0 ? HintPoint.All[best] : null;
        }

        private static string FindRoomId(Vector2 point) =>
            Services.TryGet<IRoomLocator>(out var locator) ? locator.FindRoomId(point) : string.Empty;

        private void SetActivity(Activity activity)
        {
            CurrentActivity = activity;
            _activityTime = 0f;
        }

        private void TickActivity(PlayerController player, bool chasing)
        {
            switch (CurrentActivity)
            {
                case Activity.Following:
                    _destination = FollowDestination(player, chasing);
                    break;

                case Activity.ShowingHint:
                    _destination = LeadTowardsHint(player);
                    TickHint();
                    break;

                case Activity.EnteringPassage when HasArrived(_destination) || _activityTime > _hintTravelTimeout:
                    SetActivity(Activity.BehindWall);
                    break;

                case Activity.BehindWall when _activityTime > _behindWallSeconds:
                    if (_passage != null)
                    {
                        Warp(_passage.Exit);
                        _passage.Open();
                    }

                    _passage = null;
                    SetActivity(Activity.Following);
                    break;
            }
        }

        private void TickHint()
        {
            if (!string.IsNullOrEmpty(_pendingHintLine))
            {
                if (!HasArrived(_destination) && _activityTime < _hintTravelTimeout)
                    return;

                Say(_pendingHintLine, HintPriority, false);
                _pendingHintLine = string.Empty;
                _activityTime = 0f;
            }
            else if (_activityTime > (HasArrived(_hint + _hintOffset) ? _hintStaySeconds : _hintLeadSeconds))
            {
                SetActivity(Activity.Following);
            }
        }

        private bool WillPose => _lantern != null && _lantern.IsRevealing && _posed < _poseSeconds;

        private bool IsInFrontOf(PlayerController player) => _side > 0f == player.FacingRight;

        /// <summary>
        /// Turning round does not send her behind him at once, or he could never look at her: she
        /// changes sides only once he has really walked off the other way.
        /// </summary>
        private void TickSide(PlayerController player)
        {
            var x = player.transform.position.x;
            if (player.FacingRight != _wasFacingRight)
            {
                _wasFacingRight = player.FacingRight;
                _turnedAtX = x;
            }

            if (IsInFrontOf(player) && (x - _turnedAtX) * (player.FacingRight ? 1f : -1f) > _sideSwitchDistance)
                _side = -_side;
        }

        /// <summary>Next to the hint if it is close; otherwise as far towards it as she may lead.</summary>
        private Vector2 LeadTowardsHint(PlayerController player)
        {
            Vector2 from = player.transform.position;
            var spot = _hint + _hintOffset;
            var ahead = Mathf.Clamp(spot.x - from.x, -_hintLeadDistance, _hintLeadDistance);
            // Until she is there she floats at head height, not at the hint's.
            var isNear = Mathf.Abs(spot.x - from.x) <= _hintLeadDistance;
            return new Vector2(from.x + ahead, isNear ? spot.y : from.y + _hintOffset.y);
        }

        private Vector2 FollowDestination(PlayerController player, bool chasing)
        {
            Vector2 position = player.transform.position;
            if (chasing)
            {
                var direction = _escapeDirection ?? (player.FacingRight ? Vector2.right : Vector2.left);
                var side = direction.x >= 0f ? 1f : -1f;
                return position + new Vector2(side * _chaseOffset.x, _chaseOffset.y);
            }

            // He turned to her and focused the lantern: she comes into the light.
            if (IsInFrontOf(player) && WillPose)
                return _lantern!.Cone.Origin + _lantern.Cone.Direction * _poseDistance;

            return position + new Vector2(_side * _followOffset.x, _followOffset.y);
        }

        private bool HasArrived(Vector2 point) => Vector2.Distance(transform.position, point) < ArrivedDistance;

        private void Move(PlayerController player, float deltaTime)
        {
            if (CurrentActivity == Activity.BehindWall)
                return;

            Vector2 position = transform.position;

            // A room change, a load or a fall behind: be there instead of crossing the hotel.
            // Only while following: hints and passages may legitimately be further away.
            if (CurrentActivity == Activity.Following && Vector2.Distance(position, player.transform.position) > _teleportDistance)
            {
                _side = player.FacingRight ? -1f : 1f;
                Warp((Vector2)player.transform.position + new Vector2(_side * _followOffset.x, _followOffset.y));
                return;
            }

            var target = _destination;
            var inBeam = _lantern != null && _lantern.IsLit && _lantern.Cone.Contains(position);
            SecondsInBeam = inBeam ? SecondsInBeam + deltaTime : 0f;

            if (_lantern != null && _lantern.IsLit && CurrentActivity != Activity.EnteringPassage && !WillPose)
                target = BeamAvoidance.FindClear(target, _lantern.Cone);

            transform.position = Vector2.SmoothDamp(position, target, ref _velocity,
                inBeam ? _beamSmoothTime : _smoothTime, Mathf.Infinity, deltaTime);
        }

        private void Warp(Vector2 position)
        {
            transform.position = position;
            _velocity = Vector2.zero;
            _visual.Reappear();
        }

        private void BindLantern(PlayerController player)
        {
            if (_lanternOwner == player)
                return;

            _lanternOwner = player;
            _lantern = player.GetComponent<LanternController>();
        }

        private void TickLantern(float deltaTime, GameState state)
        {
            if (_humanRemaining > 0f)
                _humanRemaining -= deltaTime;

            _sinceFocus = _lantern != null && _lantern.IsRevealing ? 0f : _sinceFocus + deltaTime;
            if (_sinceFocus > _poseRecoverSeconds)
                _posed = 0f;

            var lit = _lantern != null && _lantern.IsRevealing && _lantern.Cone.Contains(transform.position) &&
                      CurrentActivity != Activity.BehindWall;
            if (!lit)
            {
                _litTime = 0f;
                return;
            }

            _posed += deltaTime;
            var before = _litTime;
            _litTime += deltaTime;
            if (before < _litSecondsToReact && _litTime >= _litSecondsToReact)
                ReactToLight(state);
        }

        private void ReactToLight(GameState state)
        {
            _humanRemaining = _humanSeconds;
            if (state != GameState.Playing || Fading01 >= 0.5f || !Services.TryGet<IWorldFlagsService>(out var flags))
                return;

            if (flags.GetFlag(FirstLightFlag) == 0 && _firstLightDialogue != null)
            {
                // Only counts once it has really been told.
                if (Services.TryGet<DialogueRunner>(out var runner) && runner.Start(_firstLightDialogue))
                {
                    flags.SetFlag(FirstLightFlag, 1);
                    _lightLineRemaining = _lightLineCooldown;
                }

                return;
            }

            if (_lightLineRemaining > 0f || _lightLineKeys.Length == 0)
                return;

            if (Say(_lightLineKeys[_nextLightLine]))
            {
                _nextLightLine = (_nextLightLine + 1) % _lightLineKeys.Length;
                _lightLineRemaining = _lightLineCooldown;
            }
        }

        private void UpdateVisual(PlayerController player, bool chasing, float deltaTime)
        {
            var pointing = chasing || CurrentActivity == Activity.ShowingHint;
            var pose = IsHuman ? BeatrizVisual.Pose.Human : pointing ? BeatrizVisual.Pose.Point : BeatrizVisual.Pose.Float;

            bool facingRight;
            if (CurrentActivity == Activity.Following)
                facingRight = chasing ? _escapeDirection is { } escape ? escape.x >= 0f : player.FacingRight : _side < 0f; // towards him
            else
                facingRight = (CurrentActivity == Activity.ShowingHint ? _hint.x : _destination.x) >= transform.position.x;

            _visual.Tick(pose, facingRight, hidden: CurrentActivity == Activity.BehindWall, Fading01, deltaTime);
        }
    }
}
