#nullable enable

using System.IO;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Persistence
{
    /// <summary>
    /// Registers ISaveService and ISettingsService on the Boot GameObject. Start() rather than Awake() for the same
    /// reason as PlatformBootstrap: GameBootstrap.Awake() calls Services.Reset(), and
    /// Aurora.Input (where GameBootstrap lives) does not reference Aurora.Persistence.
    /// </summary>
    public sealed class PersistenceBootstrap : MonoBehaviour
    {
        private const string SavesFolder = "saves";

        [SerializeField] private ItemCatalog? _itemCatalog;

        private void Start()
        {
            var storage = new FileSaveStorage(Path.Combine(Application.persistentDataPath, SavesFolder));
            var store = new SaveSlotStore(storage);
            Services.Register<ISaveService>(new SaveService(store, _itemCatalog));
            Services.Register<ISettingsService>(new SettingsService(store));
        }
    }
}
