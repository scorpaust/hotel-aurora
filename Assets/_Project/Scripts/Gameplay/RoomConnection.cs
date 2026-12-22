#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// A door/stairwell/elevator/passage trigger zone, found and activated generically by
    /// PlayerInteractor (F1-03) via IInteractable. Builds a RoomTransitionRequest and hands
    /// it to IRoomTransitionService (Aurora.Hotel) — RoomConnection itself never resolves
    /// rooms, so Gameplay never needs to reference Hotel (see F1-02 spec items 2-3).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class RoomConnection : MonoBehaviour, IInteractable
    {
        [SerializeField] private RoomConnectionType _type = RoomConnectionType.Door;
        [SerializeField] private RoomDestination _destination;

        [Header("Optional condition (WorldFlags)")]
        [SerializeField] private string _conditionFlagKey = string.Empty;
        [SerializeField] private int _conditionRequiredValue;
        [SerializeField] private RoomDestination _fallbackDestination;

        [Tooltip("F3-02: in a chase, Tomás goes through just by running into it — nobody stops to press a key with something behind him.")]
        [SerializeField] private bool _walkThroughInChase;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        /// <summary>Editor-authoring helper — lets tooling set these private fields without SerializedObject.</summary>
        public void Configure(
            RoomConnectionType type,
            RoomDestination destination,
            string conditionFlagKey = "",
            int conditionRequiredValue = 0,
            RoomDestination fallbackDestination = default)
        {
            _type = type;
            _destination = destination;
            _conditionFlagKey = conditionFlagKey;
            _conditionRequiredValue = conditionRequiredValue;
            _fallbackDestination = fallbackDestination;
        }

        public string VerbKey => _type switch
        {
            RoomConnectionType.Door => "interact.door.open",
            RoomConnectionType.Stairwell => "interact.stairwell.climb",
            RoomConnectionType.Elevator => "interact.elevator.use",
            RoomConnectionType.Passage => "interact.passage.enter",
            _ => "interact.generic"
        };

        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => 0;

        public bool CanInteract(InteractionContext context) => true;

        public void Interact(InteractionContext context) => Activate();

        private void OnTriggerEnter2D(Collider2D other) => WalkThrough(other);

        // Also while already inside (the chase may start, or come back from a door, with him in it).
        private void OnTriggerStay2D(Collider2D other) => WalkThrough(other);

        private void WalkThrough(Collider2D other)
        {
            if (!_walkThroughInChase || !other.TryGetComponent<PlayerController>(out _))
                return;
            if (Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.Chase)
                Activate();
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureWalkThroughInChase(bool value) => _walkThroughInChase = value;

        public void Activate()
        {
            if (!Services.TryGet<IRoomTransitionService>(out var transitions) || transitions.IsTransitioning)
                return;

            var request = new RoomTransitionRequest(
                _type, _destination, _conditionFlagKey, _conditionRequiredValue, _fallbackDestination);

            _ = transitions.RequestTransitionAsync(request);
        }
    }
}
