#nullable enable

using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The balloon over a speaker's head (F2-01): draws AmbientLineQueue's current line at the
    /// speaker's SpeakerAnchor. Never takes input. Also shows Tomás's own comments
    /// (SO_TomasThought), which until F2-01 appeared on the HUD's torn paper. Only runs in
    /// Playing/Chase: in a menu or a conversation it hides and its time stops.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class AmbientBubblePanel : MonoBehaviour
    {
        private const string VisibleClass = "bubble--visible";
        private const string ThoughtSpeakerId = "tomas";

        [SerializeField] private GameEventString? _thoughtEvent;
        [SerializeField] private int _thoughtPriority = 5;
        [SerializeField] private float _thoughtDuration = 2.5f;

        private VisualElement _root = null!;
        private VisualElement _bubble = null!;
        private Label _label = null!;
        private Label _name = null!;
        [SerializeField] private SpeakerCatalog? _speakers;

        private AmbientLineQueue? _queue;
        private Camera? _camera;
        private int _shownLine = -1;
        private int _shownTexts = -1;

        public bool IsVisible { get; private set; }
        public string Text => _label.text;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _root.style.flexGrow = 1;
            _bubble = _root.Q<VisualElement>("bubble");
            _label = _root.Q<Label>("bubble-label");
            _name = _root.Q<Label>("bubble-name");

            _thoughtEvent?.Register(OnThought);
            UiText.Preload();
        }

        private void OnDisable()
        {
            _thoughtEvent?.Unregister(OnThought);
            _queue = null;
        }

        private void OnThought(string key)
        {
            if (BindQueue() is { } queue)
                queue.Enqueue(new AmbientLine(ThoughtSpeakerId, key, _thoughtPriority, _thoughtDuration));
        }

        /// <summary>Services are registered by Boot, which can come up after this object.</summary>
        private AmbientLineQueue? BindQueue()
        {
            if (_queue == null && Services.TryGet<AmbientLineQueue>(out var queue))
                _queue = queue;
            return _queue;
        }

        // LateUpdate: after Tomás and the camera have moved, or the balloon trails behind.
        private void LateUpdate()
        {
            if (BindQueue() is not { } queue)
                return;

            var allowed = Services.TryGet<IGameStateService>(out var gameState) &&
                          (gameState.CurrentState == GameState.Playing || gameState.CurrentState == GameState.Chase);
            if (allowed)
                queue.Tick(Time.deltaTime);

            var line = queue.Current;
            SetVisible(allowed && line != null);
            if (!IsVisible)
                return;

            if (_shownLine != queue.StartedCount || _shownTexts != UiText.Version)
            {
                _shownLine = queue.StartedCount;
                _shownTexts = UiText.Version;
                _label.text = UiText.Get(line!.Value.LineKey);
                DrawName(line.Value.SpeakerId);
            }

            Follow(line!.Value.SpeakerId);
        }

        private void DrawName(string speakerId)
        {
            SpokenText.Style(_bubble);
            var speaker = SpokenText.ShowsBalloonNames && _speakers != null ? _speakers.Find(speakerId) : null;
            _name.text = speaker != null ? UiText.Get(speaker.NameKey) : string.Empty;
            _name.style.display = speaker != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void SetVisible(bool visible)
        {
            if (visible == IsVisible)
                return;

            IsVisible = visible;
            _bubble.EnableInClassList(VisibleClass, visible);
        }

        private void Follow(string speakerId)
        {
            _camera = ActiveCameraResolver.Resolve(_camera);
            var size = _root.layout.size;
            var bubble = _bubble.layout.size;
            if (_camera == null || float.IsNaN(size.x) || float.IsNaN(bubble.x))
                return;

            // A voice with no body in the room speaks from the lower middle of the screen.
            var viewport = SpeakerAnchor.TryGet(speakerId, out var anchor)
                ? _camera.WorldToViewportPoint(anchor.WorldPosition)
                : new Vector3(0.5f, 0.25f);

            // The balloon's tail (bottom centre) points at the anchor; kept whole on screen.
            var x = Mathf.Clamp(viewport.x * size.x - bubble.x * 0.5f, 0f, Mathf.Max(0f, size.x - bubble.x));
            var y = Mathf.Clamp((1f - viewport.y) * size.y - bubble.y, 0f, Mathf.Max(0f, size.y - bubble.y));
            _bubble.style.translate = new Translate(x, y);
        }
    }
}
