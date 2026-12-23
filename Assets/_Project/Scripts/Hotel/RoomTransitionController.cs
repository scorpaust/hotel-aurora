#nullable enable

using System.Threading;
using Aurora.Core;
using Aurora.Gameplay;
using Unity.Cinemachine;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// Orchestrates a RoomConnection activation (F1-02 spec item 3): blocks input, fades out,
    /// resolves the (possibly flag-conditional) destination, loads/unloads the ala scene via
    /// ISceneService if needed, warps the player, swaps the camera confiner, fades back in.
    /// </summary>
    public sealed class RoomTransitionController : MonoBehaviour, IRoomTransitionService
    {
        [SerializeField] private CinemachineConfiner2D? _confiner;
        [SerializeField] private GameEvent? _fadeOutRequested;
        [SerializeField] private GameEvent? _fadeInRequested;
        [SerializeField] private float _fadeDuration = 0.25f;

        private readonly RoomLocator _locator = new();
        private string? _currentAlaSceneName;

        public bool IsTransitioning { get; private set; }

        private void OnEnable() => PlayerController.Warped += CutCamera;

        private void OnDisable() => PlayerController.Warped -= CutCamera;

        private void Start()
        {
            Services.Register<IRoomTransitionService>(this);
            Services.Register<IRoomLocator>(_locator);
        }

        /// <summary>F4-01: back in the menu its scene is gone, and the next game must wait for the new one.</summary>
        private void OnDestroy()
        {
            Services.Unregister<IRoomTransitionService>(this);
            Services.Unregister<IRoomLocator>(_locator);
        }

        /// <summary>Editor-authoring helper — lets tooling set these private fields without SerializedObject.</summary>
        public void Configure(CinemachineConfiner2D? confiner, GameEvent? fadeOutRequested, GameEvent? fadeInRequested, float fadeDuration)
        {
            _confiner = confiner;
            _fadeOutRequested = fadeOutRequested;
            _fadeInRequested = fadeInRequested;
            _fadeDuration = fadeDuration;
        }

        public async Awaitable RequestTransitionAsync(RoomTransitionRequest request, CancellationToken cancellationToken = default)
        {
            if (IsTransitioning)
                return;

            if (!Services.TryGet<IGameStateService>(out var gameState))
                return;

            IsTransitioning = true;
            // F3-02: a chase goes on in the next room; anything else comes back to Playing.
            var returnTo = gameState.CurrentState == GameState.Chase ? GameState.Chase : GameState.Playing;
            gameState.SetState(GameState.Transition);

            var destination = ResolveDestination(request);

            _fadeOutRequested?.Raise();
            await Awaitable.WaitForSecondsAsync(_fadeDuration, cancellationToken);

            if (destination.IsCrossScene && Services.TryGet<ISceneService>(out var sceneService))
                await sceneService.LoadAdditiveAsync(destination.SceneName, cancellationToken);

            if (Room.TryGetById(destination.RoomId, out var room) &&
                room.TryGetSpawnPoint(destination.SpawnId, out var spawnPoint))
            {
                PlayerController.Current?.WarpTo(spawnPoint.transform.position);

                if (_confiner != null && room.Bounds != null)
                {
                    _confiner.BoundingShape2D = room.Bounds;
                    _confiner.InvalidateBoundingShapeCache();
                }

                await UnloadPreviousAlaIfLeftAsync(room, destination, cancellationToken);
            }
            else
            {
                Debug.LogError(
                    $"[RoomTransitionController] Could not resolve destination room '{destination.RoomId}' / spawn '{destination.SpawnId}'.");
            }

            _fadeInRequested?.Raise();
            await Awaitable.WaitForSecondsAsync(_fadeDuration, cancellationToken);

            gameState.SetState(returnTo);
            IsTransitioning = false;
        }

        public bool PlaceInstantly(Vector2 position)
        {
            if (PlayerController.Current is not { } player || !Room.TryGetById(_locator.FindRoomId(position), out var room))
                return false;

            player.WarpTo(position);
            if (_confiner != null && room.Bounds != null)
            {
                _confiner.BoundingShape2D = room.Bounds;
                _confiner.InvalidateBoundingShapeCache();
            }

            return true;
        }

        /// <summary>Without this the camera's damping pans across everything between the two places.</summary>
        private void CutCamera()
        {
            if (_confiner != null && _confiner.ComponentOwner != null)
                _confiner.ComponentOwner.PreviousStateIsValid = false;
        }

        private async Awaitable UnloadPreviousAlaIfLeftAsync(
            Room arrivedRoom, RoomDestination destination, CancellationToken cancellationToken)
        {
            if (destination.IsCrossScene)
                _currentAlaSceneName = destination.SceneName;

            if (_currentAlaSceneName == null || arrivedRoom.gameObject.scene.name == _currentAlaSceneName)
                return;

            if (Services.TryGet<ISceneService>(out var sceneService))
                await sceneService.UnloadAsync(_currentAlaSceneName, cancellationToken);

            _currentAlaSceneName = null;
        }

        private static RoomDestination ResolveDestination(RoomTransitionRequest request)
        {
            var flagValue = Services.TryGet<IWorldFlagsService>(out var flags)
                ? flags.GetFlag(request.ConditionFlagKey)
                : 0;

            return RoomTransitionResolver.Resolve(request, flagValue);
        }
    }
}
