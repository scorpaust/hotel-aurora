#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Aurora.Gameplay
{
    /// <summary>
    /// A gap only a ghost fits through (F2-02 spec item 3): Tomás asks here, Beatriz goes in,
    /// comes out at the exit point and opens the way from the other side. The flag is the
    /// state, so a loaded save has the way open or closed as it was.
    /// </summary>
    public sealed class GhostPassage : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _verbKey = "interact.ghost_passage";
        [SerializeField] private int _priority;
        [SerializeField] private Transform _exit = null!;
        [SerializeField] private string _flagKey = string.Empty;
        [SerializeField] private GameEvent? _onCompleted;
        [SerializeField] private UnityEvent _onOpened = new();
        [SerializeField] private UnityEvent _onClosed = new();

        private WorldFlagBinding? _binding;
        private bool _visualOpen;

        public Vector2 Entrance => transform.position;
        public Vector2 Exit => _exit.position;

        public bool IsOpen => Services.TryGet<IWorldFlagsService>(out var flags) && flags.GetFlag(_flagKey) != 0;

        public string VerbKey => _verbKey;
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => _priority;

        /// <summary>Editor tooling only: lets a builder wire what opens on the other side.</summary>
        public UnityEvent OnOpened => _onOpened;

        /// <summary>Editor tooling only.</summary>
        public UnityEvent OnClosed => _onClosed;

        public bool CanInteract(InteractionContext context) =>
            !IsOpen && BeatrizController.Current is { } beatriz && beatriz.CanBeAsked;

        public void Interact(InteractionContext context)
        {
            if (BeatrizController.Current is { } beatriz)
                beatriz.GoThrough(this);
        }

        /// <summary>Called by Beatriz once she is on the other side.</summary>
        public void Open()
        {
            if (Services.TryGet<IWorldFlagsService>(out var flags))
                flags.SetFlag(_flagKey, 1); // the binding runs OnOpened
            _onCompleted?.Raise();
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(Transform exit, string flagKey)
        {
            _exit = exit;
            _flagKey = flagKey;
        }

        private void Awake() => _binding = new WorldFlagBinding(() => _flagKey, value => Apply(value != 0));
        private void OnDestroy() => _binding?.Unbind();

        private void Update() => _binding?.TryBind();

        private void Apply(bool open)
        {
            if (open == _visualOpen)
                return;

            _visualOpen = open;
            (open ? _onOpened : _onClosed).Invoke();
        }
    }
}
