#nullable enable

using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>Covers the screen while IGameFlowService changes place (F4-01), and drops lines left from the last game.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class LoadingCurtain : MonoBehaviour
    {
        private const string VisibleClass = "curtain--visible";

        private IGameFlowService? _flow;
        private VisualElement _curtain = null!;
        private Label _label = null!;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _curtain = root.Q<VisualElement>("curtain");
            _label = root.Q<Label>("curtain-label");
        }

        private void Update()
        {
            if (_flow != null || !Services.TryGet<IGameFlowService>(out var flow))
                return;
            _flow = flow;
            flow.BusyChanged += OnBusyChanged;
        }

        private void OnDestroy()
        {
            if (_flow != null)
                _flow.BusyChanged -= OnBusyChanged;
        }

        private void OnBusyChanged(bool busy)
        {
            _label.text = UiText.Get("ui.loading");
            _curtain.EnableInClassList(VisibleClass, busy);
            if (Services.TryGet<AmbientLineQueue>(out var lines))
                lines.Clear();
        }
    }
}
