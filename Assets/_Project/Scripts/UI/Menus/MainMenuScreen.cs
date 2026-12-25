#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The first thing seen (F4-01, uispec.md §3.1–3.2), in the MainMenu scene: once per session the
    /// content warning (whose key press gives the browser's canvas focus and unlocks sound), then the
    /// Aurora at night, its windows lighting up one by one. Closing it does nothing: there is nowhere to go back to.
    /// </summary>
    public sealed class MainMenuScreen : MenuScreen
    {
        private const string SplashHiddenClass = "splash--hidden";
        private const string PromptDimClass = "splash__prompt--dim";
        private const string LitClass = "menu-window--lit";
        private const string CoveredClass = "main-menu--covered";

        [Tooltip("The windows that light up, in pixels of the facade texture (top-left origin), in lighting order.")]
        [SerializeField] private Rect[] _windows = Array.Empty<Rect>();
        [SerializeField] private float _facadeSize = 1024f;
        [SerializeField] private Vector2 _windowInterval = new(2f, 4f);
        [SerializeField] private AudioSource? _ambience;
        [SerializeField] private AudioSource? _effects;
        [SerializeField] private AudioClip? _bell;
        [SerializeField] private AudioClip? _windowClick;
        [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.5f;

        private readonly List<VisualElement> _windowElements = new();
        private VisualElement _splash = null!;
        private VisualElement _prompt = null!;
        private IDisposable? _anyButton;
        private bool _splashOpen;
        private float _promptTimer;
        private float _nextWindow;
        private int _lit;

        protected override string ContainerName => "main-menu";
        protected override bool ShowsWhenCovered => true;

        protected override void Build()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _splash = root.Q<VisualElement>("splash");
            _splash.Query<Label>().ForEach(label =>
            {
                label.userData ??= label.text;
                if ((string)label.userData == "ui.splash.any_key" && UnityEngine.Device.Application.isMobilePlatform)
                    label.userData = "ui.splash.touch";
                label.text = UiText.Get((string)label.userData);
            });
            _prompt = root.Q<VisualElement>("splash-prompt");
            _splash.RegisterCallback<PointerUpEvent>(_ => DismissSplash()); // a finger is no key

            Add(new MenuEntry(Container.Q<VisualElement>("menu-continue"), Continue, available: () => LatestSlot > 0));
            Add(new MenuEntry(Container.Q<VisualElement>("menu-new"), () => Find<SlotsScreen>()?.Open(newGame: true)));
            Add(new MenuEntry(Container.Q<VisualElement>("menu-load"), () => Find<SlotsScreen>()?.Open(newGame: false), available: () => LatestSlot > 0));
            Add(new MenuEntry(Container.Q<VisualElement>("menu-options"), () => Find<OptionsScreen>()?.Show()));
            Add(new MenuEntry(Container.Q<VisualElement>("menu-credits"), () => Find<CreditsScreen>()?.Show()));
            Add(new MenuEntry(Container.Q<VisualElement>("menu-quit"), Application.Quit, available: CanQuit));
            BuildWindows();
        }

        private static int LatestSlot => Services.TryGet<IGameFlowService>(out var flow) ? flow.LatestSlot : 0;

        /// <summary>A page cannot close itself.</summary>
        private static bool CanQuit() => Application.platform != RuntimePlatform.WebGLPlayer;

        /// <summary>Each window is a clipped look at the texture with every light on, faded in over the dark facade.</summary>
        private void BuildWindows()
        {
            var layer = Container.Q<VisualElement>("menu-windows");
            layer.Clear();
            _windowElements.Clear();
            foreach (var window in _windows)
            {
                var clip = new VisualElement { pickingMode = PickingMode.Ignore };
                clip.AddToClassList("menu-window");
                clip.style.left = Length.Percent(window.x / _facadeSize * 100f);
                clip.style.top = Length.Percent(window.y / _facadeSize * 100f);
                clip.style.width = Length.Percent(window.width / _facadeSize * 100f);
                clip.style.height = Length.Percent(window.height / _facadeSize * 100f);
                var light = new VisualElement { pickingMode = PickingMode.Ignore };
                light.AddToClassList("menu-window__light");
                light.style.left = Length.Percent(-window.x / window.width * 100f);
                light.style.top = Length.Percent(-window.y / window.height * 100f);
                light.style.width = Length.Percent(_facadeSize / window.width * 100f);
                light.style.height = Length.Percent(_facadeSize / window.height * 100f);
                clip.Add(light);
                layer.Add(clip);
                _windowElements.Add(clip);
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            UiScaler.Include(GetComponent<UIDocument>().panelSettings);
            _lit = 0;
            _splashOpen = !(Services.TryGet<IGameFlowService>(out var flow) && flow.SplashSeen);
            SetSplashVisible(_splashOpen);
            if (_splashOpen)
                _anyButton = InputSystem.onAnyButtonPress.Subscribe(new AnyButton(DismissSplash));
            else
                StartAmbience();
        }

        protected override void OnDisable()
        {
            _anyButton?.Dispose();
            _anyButton = null;
            base.OnDisable();
        }

        protected override void Update()
        {
            base.Update();
            if (_splashOpen)
            {
                // Breathes at 0.5 Hz (the change itself is a slow transition).
                _promptTimer += Time.unscaledDeltaTime;
                _prompt.EnableInClassList(PromptDimClass, _promptTimer % 2f > 1f);
                return;
            }

            if (!IsVisible && Services.TryGet<IGameStateService>(out var state) && state.CurrentState == GameState.MainMenu)
            {
                Show();
                _nextWindow = Time.unscaledTime + 1f;
                if (IsVisible && Services.TryGet<IGameFlowService>(out var flow) && flow.TakeFailure())
                    Find<ConfirmScreen>()?.Tell("ui.error.game");
            }

            LightWindows();
        }

        private void LightWindows()
        {
            if (!IsVisible || _lit >= _windowElements.Count || Time.unscaledTime < _nextWindow)
                return;
            _windowElements[_lit].AddToClassList(LitClass);
            // Spread by position in the list, not at random: always the same evening.
            _nextWindow = Time.unscaledTime + Mathf.Lerp(_windowInterval.x, _windowInterval.y, _lit * 0.618f % 1f);
            _lit++;
            if (_effects != null && _windowClick != null)
                _effects.PlayOneShot(_windowClick, 0.12f);
        }

        public void DismissSplash()
        {
            if (!_splashOpen)
                return;
            _splashOpen = false;
            _anyButton?.Dispose();
            _anyButton = null;
            SetSplashVisible(false);
            if (Services.TryGet<IGameFlowService>(out var flow))
                flow.SplashSeen = true;
            if (_effects != null && _bell != null)
                _effects.PlayOneShot(_bell, 0.5f);
            StartAmbience();
        }

        /// <summary>It fades by opacity, which alone would leave it there taking every click from the menu.</summary>
        private void SetSplashVisible(bool visible)
        {
            _splash.EnableInClassList(SplashHiddenClass, !visible);
            _splash.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
        }

        private void StartAmbience()
        {
            if (Services.TryGet<IAudioService>(out var audio))
                audio.MenuOpen = true;
            if (_ambience == null || _ambience.clip == null)
                return;
            _ambience.loop = true;
            _ambience.volume = _ambienceVolume;
            _ambience.Play();
        }

        protected override void GoBack()
        {
        }

        protected override void OnCovered()
        {
            base.OnCovered();
            Container.EnableInClassList(CoveredClass, true);
        }

        protected override void OnUncovered()
        {
            Container.EnableInClassList(CoveredClass, false);
            base.OnUncovered();
        }

        private static void Continue()
        {
            var slot = LatestSlot;
            if (slot == 0)
                return;
            UIRouter.Current.CloseAll(resume: false);
            _ = Services.Get<IGameFlowService>().LoadGameAsync(slot);
        }

        private sealed class AnyButton : IObserver<InputControl>
        {
            private readonly Action _pressed;

            public AnyButton(Action pressed) => _pressed = pressed;

            public void OnNext(InputControl control) => _pressed();

            public void OnCompleted()
            {
            }

            public void OnError(Exception error)
            {
            }
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(Rect[] windows, AudioSource ambience, AudioSource effects, AudioClip? bell, AudioClip? windowClick)
        {
            _windows = windows;
            _ambience = ambience;
            _effects = effects;
            _bell = bell;
            _windowClick = windowClick;
        }
    }
}
