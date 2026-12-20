#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.UI
{
    /// <summary>
    /// Registers ILocalizationService on the Boot GameObject and starts loading the texts (F2-04).
    /// Start() for the same reason as PersistenceBootstrap, and after it: the saved language is in
    /// the settings it registers. GameBootstrap waits for IsReady before opening the main menu.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class LocalizationBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Services.Register<ILocalizationService>(UiText.Service);
            UiText.Service.Start(UiText.SavedLocale);
        }
    }
}
