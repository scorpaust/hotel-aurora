#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Dev-only save menu (F1-06 spec item 8): pick a slot, save / load / go back to the last
    /// checkpoint / delete, list the world flags, and jump into the sandbox from a build (so the
    /// Web build can be tested end to end). DebugMenu (F9 / R3) toggles it — the action exists
    /// in both the Gameplay and UI maps so it also opens from the main menu.
    ///
    /// Without AURORA_DEV the GameObject removes itself in Awake, so release builds never run
    /// it but the scene reference never turns into a missing script either.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class DebugSavePanel : MonoBehaviour
    {
        private const string SandboxScene = "SCN_PrototypeSandbox";
        private const string MainMenuScene = "MainMenu";

        private enum Row
        {
            Slot,
            Save,
            Load,
            Delete,
            Sandbox,
            // F1-11: no chases (F3-02) or memories (F2-03) yet — these let the HUD be tested.
            Chase,
            Memory,
            Language, // F2-04: until the options menu exists (F4-01)
            ForceEvent, // F3-03: fire a living-hotel event in this room, ignoring the tension
            BossMusic, // F4-03: until there is a boss to fight (F5-02)
            Cutscene // F4-04: any scene whose stage is loaded, seen or not
        }

        private static readonly Row[] Rows = (Row[])Enum.GetValues(typeof(Row));
        private static readonly HotelEventKind[] EventKinds = (HotelEventKind[])Enum.GetValues(typeof(HotelEventKind));
        private int _forcedKind;
        private int _cutscene;

        [SerializeField] private StyleSheet? _styleSheet;
        [SerializeField] private GameEventString? _memoryRecovered;
        [SerializeField] private string _testMemoryTitleKey = "memoria.teste.titulo";

        private readonly DirectionEdgeDetector _navigateEdge = new();
        private readonly List<Label> _rowLabels = new();
        private readonly StringBuilder _builder = new();

        private VisualElement _panel = null!;
        private Label _title = null!;
        private Label _status = null!;
        private Label _flags = null!;
        private IInputService? _input;
        private int _selected;
        private bool _visible;
        private bool _pausedByPanel;
        private bool _busy;
        private string _lastResultKey = string.Empty;

        public bool IsVisible => _visible;

        private void Awake()
        {
#if !AURORA_DEV
            Destroy(gameObject);
#endif
        }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;
            if (_styleSheet != null)
                root.styleSheets.Add(_styleSheet);

            _panel = new VisualElement();
            _panel.AddToClassList("debug-save");
            _title = new Label();
            _title.AddToClassList("debug-save__title");
            _panel.Add(_title);

            _rowLabels.Clear();
            for (var i = 0; i < Rows.Length; i++)
            {
                var index = i;
                var label = new Label();
                label.AddToClassList("debug-save__row");
                label.RegisterCallback<ClickEvent>(_ =>
                {
                    _selected = index;
                    Activate(Rows[index]);
                });
                _rowLabels.Add(label);
                _panel.Add(label);
            }

            _status = new Label();
            _status.AddToClassList("debug-save__status");
            _panel.Add(_status);
            _flags = new Label();
            _flags.AddToClassList("debug-save__flags");
            _panel.Add(_flags);

            root.Add(_panel);
            UiText.Loaded += OnTextsChanged;
            UiText.Preload();
        }

        private void OnDisable() => UiText.Loaded -= OnTextsChanged;

        private void OnTextsChanged()
        {
            if (_visible)
                Refresh();
        }

        private void Update()
        {
            if (_input == null)
            {
                if (!Services.TryGet<IInputService>(out var input))
                    return;
                _input = input;
            }

            if (_input.Gameplay.DebugMenu.WasPressedThisFrame() || _input.UI.DebugMenu.WasPressedThisFrame())
            {
                SetVisible(!_visible);
                return;
            }

            if (!_visible)
                return;

            if (_input.UI.Back.WasPressedThisFrame() || _input.UI.Cancel.WasPressedThisFrame())
            {
                SetVisible(false);
                return;
            }

            switch (_navigateEdge.Update(_input.UI.Navigate.ReadValue<Vector2>()))
            {
                case CardinalDirection.Up:
                    _selected = (_selected + Rows.Length - 1) % Rows.Length;
                    Refresh();
                    break;
                case CardinalDirection.Down:
                    _selected = (_selected + 1) % Rows.Length;
                    Refresh();
                    break;
                case CardinalDirection.Left when Rows[_selected] == Row.Slot:
                    ChangeSlot(-1);
                    break;
                case CardinalDirection.Right when Rows[_selected] == Row.Slot:
                    ChangeSlot(1);
                    break;
                case CardinalDirection.Left when Rows[_selected] == Row.ForceEvent:
                    _forcedKind = (_forcedKind + EventKinds.Length - 1) % EventKinds.Length;
                    Refresh();
                    break;
                case CardinalDirection.Right when Rows[_selected] == Row.ForceEvent:
                    _forcedKind = (_forcedKind + 1) % EventKinds.Length;
                    Refresh();
                    break;
                case CardinalDirection.Left when Rows[_selected] == Row.Cutscene:
                    ChangeCutscene(-1);
                    break;
                case CardinalDirection.Right when Rows[_selected] == Row.Cutscene:
                    ChangeCutscene(1);
                    break;
                case CardinalDirection.Left when Rows[_selected] == Row.Language:
                    ChangeLanguage(-1);
                    break;
                case CardinalDirection.Right when Rows[_selected] == Row.Language:
                    ChangeLanguage(1);
                    break;
            }

            if (_input.UI.Submit.WasPressedThisFrame())
                Activate(Rows[_selected]);
        }

        private void SetVisible(bool visible)
        {
            _visible = visible;
            _panel.EnableInClassList("debug-save--visible", visible);
            UIRouter.Current.InputBlocked = visible; // the menus below must not move with it

            if (Services.TryGet<IGameStateService>(out var gameState))
            {
                // The Pause context keeps Gameplay + UI enabled, so the panel stays usable.
                if (visible && gameState.CurrentState == GameState.Playing)
                {
                    gameState.SetState(GameState.Paused);
                    _pausedByPanel = gameState.CurrentState == GameState.Paused;
                }
                else if (!visible && _pausedByPanel)
                {
                    if (gameState.CurrentState == GameState.Paused)
                        gameState.SetState(GameState.Playing);
                    _pausedByPanel = false;
                }
            }

            if (visible)
            {
                _navigateEdge.Reset();
                Refresh();
            }
        }

        private void ChangeSlot(int delta)
        {
            if (!Services.TryGet<ISaveService>(out var saves))
                return;

            var next = (saves.ActiveSlot - 1 + delta + saves.SlotCount) % saves.SlotCount + 1;
            saves.SetActiveSlot(next);
            Refresh();
        }

        private void ChangeCutscene(int delta)
        {
            var count = CutsceneStage.All.Count;
            if (count > 0)
                _cutscene = (_cutscene + delta + count) % count;
            Refresh();
        }

        private CutsceneDefinition? SelectedCutscene =>
            CutsceneStage.All.Count > 0 ? CutsceneStage.All[_cutscene % CutsceneStage.All.Count].Definition : null;

        private static void ChangeLanguage(int delta)
        {
            if (!Services.TryGet<ILocalizationService>(out var texts) || !texts.IsReady)
                return;

            var locales = texts.AvailableLocales.ToList();
            var next = (locales.IndexOf(texts.LocaleCode) + delta + locales.Count) % locales.Count;
            _ = texts.SetLocaleAsync(locales[next]);
        }

        private async void Activate(Row row)
        {
            if (_busy || !Services.TryGet<ISaveService>(out var saves))
                return;

            _busy = true;
            try
            {
                switch (row)
                {
                    case Row.Slot:
                        ChangeSlot(1);
                        break;
                    case Row.Save:
                        // Without a checkpoint this session there is no room to come back to.
                        var hasRoom = saves.LastCheckpoint.IsValid;
                        _lastResultKey = !await saves.SaveAsync(default) ? "ui.debug.result.failed"
                            : hasRoom ? "ui.debug.result.saved" : "ui.debug.result.saved_no_room";
                        break;
                    case Row.Load:
                        // Close first (back to Playing if the panel paused); the load also ends in Playing.
                        SetVisible(false);
                        await UnloadMainMenuAsync();
                        UIRouter.Current.CloseAll(resume: false);
                        _lastResultKey = await saves.LoadAsync(saves.ActiveSlot) ? "ui.debug.result.loaded" : "ui.debug.result.empty";
                        break;
                    case Row.Delete:
                        await saves.DeleteAsync(saves.ActiveSlot);
                        _lastResultKey = "ui.debug.result.deleted";
                        break;
                    case Row.Sandbox:
                        _pausedByPanel = false;
                        SetVisible(false);
                        UIRouter.Current.CloseAll(resume: false);
                        await OpenSandboxAsync();
                        break;
                    case Row.ForceEvent:
                        _lastResultKey = Services.TryGet<IHotelDirector>(out var director) && director.Force(EventKinds[_forcedKind])
                            ? "ui.debug.result.event_forced" : "ui.debug.result.no_event";
                        break;
                    case Row.Chase:
                        SetVisible(false);
                        ToggleChase();
                        break;
                    case Row.Memory:
                        SetVisible(false);
                        _memoryRecovered?.Raise(_testMemoryTitleKey);
                        break;
                    case Row.Language:
                        ChangeLanguage(1);
                        break;
                    case Row.Cutscene when SelectedCutscene is { } cutscene:
                        SetVisible(false); // back to Playing first
                        if (Services.TryGet<CutscenePlayer>(out var cutscenes))
                            cutscenes.Play(cutscene, again: true);
                        break;
                    case Row.BossMusic:
                        if (Services.TryGet<IAudioService>(out var audio))
                            audio.BossFight = !audio.BossFight;
                        SetVisible(false);
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[DebugSavePanel] {row} failed: {e.Message}");
                _lastResultKey = "ui.debug.result.failed";
            }
            finally
            {
                _busy = false;
            }

            if (_visible)
                Refresh();
        }

        private static void ToggleChase()
        {
            if (!Services.TryGet<IGameStateService>(out var gameState))
                return;

            if (gameState.CurrentState == GameState.Chase)
                gameState.SetState(GameState.Playing);
            else if (gameState.CurrentState == GameState.Playing)
                gameState.SetState(GameState.Chase);
        }

        private static async Awaitable UnloadMainMenuAsync()
        {
            if (SceneManager.GetSceneByName(MainMenuScene).isLoaded && Services.TryGet<ISceneService>(out var scenes))
                await scenes.UnloadAsync(MainMenuScene);
        }

        private static async Awaitable OpenSandboxAsync()
        {
            if (!Services.TryGet<ISceneService>(out var scenes))
                return;

            await UnloadMainMenuAsync();
            if (!SceneManager.GetSceneByName(SandboxScene).isLoaded)
                await scenes.LoadAdditiveAsync(SandboxScene);

            if (Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState != GameState.Playing)
                gameState.SetState(GameState.Playing);
        }

        private void Refresh()
        {
            Services.TryGet<ISaveService>(out var saves);
            var slot = saves != null ? saves.ActiveSlot : 1;
            _title.text = UiText.Get("ui.debug.title");

            for (var i = 0; i < Rows.Length; i++)
            {
                _rowLabels[i].EnableInClassList("debug-save__row--selected", i == _selected);
                _rowLabels[i].text = Rows[i] switch
                {
                    Row.Slot => UiText.Format("ui.debug.slot", slot),
                    Row.Language => UiText.Format("ui.debug.language", UiText.Get($"language.{UiText.Service.LocaleCode}")),
                    Row.ForceEvent => UiText.Format("ui.debug.force_event", UiText.Get($"ui.debug.event.{EventKinds[_forcedKind]}")),
                    Row.Cutscene => UiText.Format("ui.debug.cutscene", SelectedCutscene is { } cutscene ? cutscene.Id : "-"),
                    _ => UiText.Get(RowKey(Rows[i]))
                };
            }

            _builder.Clear();
            var summary = saves?.GetSummary(slot);
            _builder.Append(summary != null
                ? UiText.Format("ui.debug.saved_at", summary.TimestampUtc, summary.RoomId, Mathf.RoundToInt(summary.PlayTimeSeconds))
                : UiText.Get("ui.debug.empty_slot"));
            if (!string.IsNullOrEmpty(_lastResultKey))
                _builder.Append('\n').Append(UiText.Get(_lastResultKey));
            _status.text = _builder.ToString();

            _builder.Clear();
            _builder.Append(UiText.Get("ui.debug.flags")).Append('\n');
            if (Services.TryGet<IWorldFlagsService>(out var flags))
            {
                foreach (var pair in flags.Snapshot().OrderBy(p => p.Key, StringComparer.Ordinal))
                    _builder.Append(pair.Key).Append(" = ").Append(pair.Value).Append('\n');
            }

            _flags.text = _builder.ToString();
        }

        private static string RowKey(Row row) => row switch
        {
            Row.Save => "ui.debug.save",
            Row.Load => "ui.debug.load",
            Row.Delete => "ui.debug.delete",
            Row.Sandbox => "ui.debug.sandbox",
            Row.Chase => "ui.debug.chase",
            Row.Memory => "ui.debug.memory",
            Row.BossMusic => "ui.debug.boss_music",
            _ => "ui.debug.slot"
        };
    }
}
