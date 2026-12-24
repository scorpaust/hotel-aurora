#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// For whoever cannot hear it (F4-02, uispec.md §3.8): when a threat out of sight makes a sound, an
    /// arrow at that edge of the screen, for a moment. Only if the player turned it on; nothing blinks,
    /// it stays while the sounds keep coming. Lives on the HUD's document.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ThreatArrows : MonoBehaviour
    {
        private const string BaseClass = "threat-arrow";
        private const string VisibleClass = "threat-arrow--visible";

        [Tooltip("Farther than this from the middle of the screen nobody would hear it anyway (units).")]
        [SerializeField] private float _hearingDistance = 14f;
        [SerializeField] private float _seconds = 0.9f;

        private readonly VisualElement[] _arrows = new VisualElement[2];
        private readonly float[] _until = new float[2];
        private readonly bool[] _shown = new bool[2];
        private ThreatSounds? _sounds;
        private Camera? _camera;

        public bool IsShowing(bool right) => _shown[right ? 1 : 0];

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            for (var i = 0; i < 2; i++)
            {
                var arrow = new VisualElement { name = i == 0 ? "threat-left" : "threat-right", pickingMode = PickingMode.Ignore };
                arrow.AddToClassList(BaseClass);
                arrow.AddToClassList(i == 0 ? "threat-arrow--left" : "threat-arrow--right");
                arrow.generateVisualContent += Draw;
                root.Add(arrow);
                _arrows[i] = arrow;
                _shown[i] = false;
            }
        }

        private void OnDisable()
        {
            foreach (var arrow in _arrows)
                arrow?.RemoveFromHierarchy();
            if (_sounds != null)
                _sounds.Heard -= OnHeard;
            _sounds = null;
        }

        private void Update()
        {
            if (_sounds == null && Services.TryGet<ThreatSounds>(out var sounds))
            {
                _sounds = sounds;
                sounds.Heard += OnHeard;
            }

            for (var i = 0; i < 2; i++)
            {
                var visible = Time.time < _until[i] && IsAllowed();
                if (visible == _shown[i])
                    continue;
                _shown[i] = visible;
                _arrows[i].EnableInClassList(VisibleClass, visible);
            }
        }

        private static bool IsAllowed() =>
            Services.TryGet<ISettingsService>(out var settings) && settings.ThreatArrows &&
            Services.TryGet<IGameStateService>(out var state) && state.CurrentState is GameState.Playing or GameState.Chase;

        private void OnHeard(Vector2 position)
        {
            if (!IsAllowed())
                return;
            _camera = ActiveCameraResolver.Resolve(_camera);
            if (_camera == null || Mathf.Abs(position.x - _camera.transform.position.x) > _hearingDistance)
                return;
            var view = _camera.WorldToViewportPoint(position);
            if (view.x is >= 0f and <= 1f && view.y is >= 0f and <= 1f)
                return; // in sight: it speaks for itself
            var side = view.x < 0.5f ? 0 : 1;
            _until[side] = Time.time + _seconds;
            _arrows[side].style.top = Length.Percent(Mathf.Clamp(1f - view.y, 0.25f, 0.75f) * 100f);
        }

        /// <summary>Two chevrons pointing out, like sound going past.</summary>
        private static void Draw(MeshGenerationContext context)
        {
            var element = context.visualElement;
            var area = element.contentRect;
            var painter = context.painter2D;
            painter.strokeColor = element.resolvedStyle.color;
            painter.lineWidth = 6f;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            var left = element.name == "threat-left";
            for (var i = 0; i < 2; i++)
            {
                var tip = area.width * (0.15f + 0.35f * i);
                var back = tip + area.width * 0.35f;
                painter.BeginPath();
                painter.MoveTo(At(back, 0.12f));
                painter.LineTo(At(tip, 0.5f));
                painter.LineTo(At(back, 0.88f));
                painter.Stroke();
            }

            Vector2 At(float x, float y) => new(left ? x : area.width - x, area.height * y);
        }
    }
}
