#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>
    /// Registers the narrative services on the Boot GameObject. Start() rather than Awake() for
    /// the same reason as PersistenceBootstrap: GameBootstrap.Awake() calls Services.Reset().
    /// </summary>
    public sealed class NarrativeBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Services.Register(new DialogueRunner());
            Services.Register(new AmbientLineQueue());
            Services.Register(gameObject.AddComponent<CutscenePlayer>());
            Services.Register(new MemoryJournal(Services.Get<IWorldFlagsService>()));
        }
    }
}
