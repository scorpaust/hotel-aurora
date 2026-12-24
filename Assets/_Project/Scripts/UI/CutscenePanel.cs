#nullable enable

using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// What a cutscene shows over the picture (F4-04): the bars, the fades, the line being said and how to skip.
    /// Only draws CutscenePlayer. The skip prompt shows for the first seconds and whenever its button is down.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CutscenePanel : MonoBehaviour
    {
        private const string PlayingClass = "cutscene--playing";
        private const string SubtitleClass = "cutscene__subtitle--visible";
        private const string SkipClass = "cutscene__skip--visible";
        private const float PromptSeconds = 4f;

        [SerializeField] private SpeakerCatalog? _speakers;

        private PromptGlyph _glyph = null!;
        private CutscenePlayer? _player;
        private VisualElement _root = null!;
        private VisualElement _black = null!;
        private Label _subtitle = null!;
        private Label _name = null!;
        private VisualElement _skip = null!;
        private Label _skipLabel = null!;
        private VisualElement _skipFill = null!;
        private string _shownKey = string.Empty;
        private int _shownTexts = -1;
        private int _shownPrompt = -2;
        private float _shownBlack = -1f;
        private float _shownProgress = -1f;

        public string Subtitle => _shownKey.Length > 0 ? _subtitle.text : string.Empty;
        public string Speaker => _shownKey.Length > 0 ? _name.text : string.Empty;
        public bool ShowsSkip { get; private set; }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;
            _root = root.Q<VisualElement>("cutscene");
            _black = root.Q<VisualElement>("cutscene-black");
            _subtitle = root.Q<Label>("cutscene-subtitle");
            _name = root.Q<Label>("cutscene-name");
            _skip = root.Q<VisualElement>("cutscene-skip");
            _skipLabel = root.Q<Label>("cutscene-skip-label");
            _skipFill = root.Q<VisualElement>("cutscene-skip-fill");
            _glyph = new PromptGlyph();
            _skip.Insert(0, _glyph);
            UiText.Preload();
        }

        // LateUpdate: after CutscenePlayer has moved on.
        private void LateUpdate()
        {
            if (_player == null && Services.TryGet<CutscenePlayer>(out var player))
                _player = player;
            if (_player == null)
                return;

            var playing = _player.IsPlaying;
            _root.EnableInClassList(PlayingClass, playing);
            if (!Mathf.Approximately(_shownBlack, _player.Black))
            {
                _shownBlack = _player.Black;
                _black.style.opacity = _shownBlack;
            }

            DrawSubtitle(_player.SubtitleKey, _player.SubtitleSpeaker);
            DrawSkip(playing);
        }

        private void DrawSubtitle(string key, string speakerId)
        {
            if (key != _shownKey)
            {
                _shownKey = key;
                _shownTexts = -1;
                _subtitle.parent.EnableInClassList(SubtitleClass, key.Length > 0);
                SpokenText.Style(_root);
            }

            // The old line stays in place while it fades out.
            if (key.Length == 0 || _shownTexts == UiText.Version)
                return;
            _shownTexts = UiText.Version;
            _subtitle.text = UiText.Get(key);
            // Always, unlike the balloons: with nobody's mouth moving there is no other way to tell.
            var speaker = speakerId.Length > 0 && _speakers != null ? _speakers.Find(speakerId) : null;
            _name.text = speaker != null ? UiText.Get(speaker.NameKey) : string.Empty;
            _name.style.display = speaker != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void DrawSkip(bool playing)
        {
            var progress = _player!.SkipProgress;
            ShowsSkip = playing && (progress > 0f || _player.Elapsed < PromptSeconds);
            _skip.EnableInClassList(SkipClass, ShowsSkip);
            if (!ShowsSkip)
                return;

            if (!Mathf.Approximately(_shownProgress, progress))
            {
                _shownProgress = progress;
                _skipFill.style.width = Length.Percent(progress * 100f);
            }

            var version = InputPrompts.Version * 31 + UiText.Version;
            if (_shownPrompt == version)
                return;
            _shownPrompt = version;
            _glyph.Show(InputPrompts.CutsceneSkip);
            _skipLabel.text = UiText.Get("ui.cutscene.skip");
        }
    }
}
