#nullable enable

using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Walking into this area starts a cutscene (F4-04), once per visit and, if it plays only once, once per
    /// save. It waits for the game to be in Playing: arriving through a door, he lands on it mid-transition.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class CutsceneTrigger : MonoBehaviour
    {
        [SerializeField] private CutsceneDefinition? _cutscene;

        private bool _waiting;

        public void Configure(CutsceneDefinition cutscene) => _cutscene = cutscene;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsTomas(other))
                _waiting = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsTomas(other))
                _waiting = false;
        }

        /// <summary>A memory plays over this very room, whose zones are still there under it.</summary>
        private static bool InAMemory()
        {
            var scenes = MemoryScene.All;
            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i] != null && scenes[i].IsPlaying)
                    return true;
            }

            return false;
        }

        private static bool IsTomas(Collider2D other) => other.GetComponentInParent<PlayerController>() != null;

        private void Update()
        {
            if (!_waiting || !Services.TryGet<IGameStateService>(out var gameState) || gameState.CurrentState != GameState.Playing ||
                !Services.TryGet<CutscenePlayer>(out var player) || !Services.TryGet<IWorldFlagsService>(out var flags) ||
                (Services.TryGet<ISaveService>(out var saves) && saves.IsRestoring) || InAMemory())
                return;
            _waiting = false;
            if (_cutscene != null && _cutscene.IsSpent(flags))
                return;
            player.Play(_cutscene);
        }
    }
}
