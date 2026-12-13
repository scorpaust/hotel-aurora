#nullable enable

using System;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// Automatic checkpoint (F1-06 spec item 5): a trigger in a room that saves when Tomás
    /// enters it — including arriving through a door, where he is warped onto the spawn during
    /// the Transition state — once per visit. A visit ends when he leaves the trigger, so coming
    /// back later saves again. Ignored while a save is being restored (ISaveService.IsRestoring),
    /// so loading a game at this checkpoint does not immediately save it again.
    /// The bell sound hooks onto <see cref="_onSaved"/> in F4-03; for now it drives the toast.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string _roomId = string.Empty;
        [SerializeField] private string _spawnId = string.Empty;
        [SerializeField] private GameEvent? _onSaved;

        public bool SavedThisVisit { get; private set; }
        public int SaveCount { get; private set; }

        public RoomDestination Destination => new(_roomId, _spawnId, gameObject.scene.name);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (SavedThisVisit || !other.TryGetComponent<PlayerController>(out _))
                return;

            if (!Services.TryGet<ISaveService>(out var saveService) || saveService.IsRestoring)
                return;

            if (!Services.TryGet<IGameStateService>(out var gameState) || !CanSaveIn(gameState.CurrentState))
                return;

            SavedThisVisit = true;
            Save(saveService);
        }

        private static bool CanSaveIn(GameState state) =>
            state == GameState.Playing || state == GameState.Chase || state == GameState.Transition;

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerController>(out _))
                SavedThisVisit = false;
        }

        private async void Save(ISaveService saveService)
        {
            try
            {
                if (!await saveService.SaveAsync(Destination))
                    return;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Checkpoint] Save failed: {e.Message}");
                return;
            }

            SaveCount++;
            if (this != null)
                _onSaved?.Raise();
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string roomId, string spawnId, GameEvent? onSaved)
        {
            _roomId = roomId;
            _spawnId = spawnId;
            _onSaved = onSaved;
        }
    }
}
