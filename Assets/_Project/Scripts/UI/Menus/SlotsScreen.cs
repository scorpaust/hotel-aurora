#nullable enable

using System;
using System.Globalization;
using System.Linq;
using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The three saved games as luggage tags (F4-01). For a new game any tag can be chosen (one in
    /// use asks first); for loading, only those in use. Deleting is a separate row below and asks.
    /// </summary>
    public sealed class SlotsScreen : MenuScreen
    {
        private const string EmptyClass = "slot--empty";

        [Tooltip("Names the rooms the saves are in.")]
        [SerializeField] private GuestBookCatalog? _catalog;

        private Label _title = null!;
        private VisualElement[] _tags = Array.Empty<VisualElement>();
        private bool _newGame;

        protected override string ContainerName => "slots";
        protected override int Columns => 3;

        protected override void Build()
        {
            _title = Container.Q<Label>("slots-title");
            _tags = new VisualElement[Columns];
            for (var i = 0; i < Columns; i++)
            {
                var slot = i + 1;
                _tags[i] = Container.Q<VisualElement>($"slot-{slot}");
                Add(new MenuEntry(_tags[i], () => Choose(slot), available: () => _newGame || IsReadable(slot)));
            }

            for (var i = 0; i < Columns; i++)
            {
                var slot = i + 1;
                Add(new MenuEntry(Container.Q<VisualElement>($"slot-delete-{slot}"), () => AskDelete(slot), available: () => HasSave(slot)));
            }

            Add(new MenuEntry(Container.Q<VisualElement>("slots-back"), Hide, isBack: true));
        }

        public void Open(bool newGame)
        {
            _newGame = newGame;
            Show();
        }

        private static bool IsReadable(int slot) => Services.TryGet<ISaveService>(out var saves) && saves.GetSummary(slot) != null;

        private static bool HasSave(int slot) => Services.TryGet<ISaveService>(out var saves) && saves.HasSave(slot);

        protected override void Refresh()
        {
            _title.userData = _newGame ? "ui.slots.new" : "ui.slots.load";
            _title.text = UiText.Get((string)_title.userData);
            Services.TryGet<ISaveService>(out var saves);
            for (var i = 0; i < _tags.Length; i++)
            {
                var summary = saves?.GetSummary(i + 1);
                _tags[i].EnableInClassList(EmptyClass, summary == null);
                Fill(i, "number", UiText.Format("ui.slots.number", i + 1));
                Fill(i, "room", summary == null ? UiText.Get(HasSave(i + 1) ? "ui.slots.unreadable" : "ui.slots.empty") : RoomName(summary.RoomId));
                Fill(i, "date", summary == null ? string.Empty : Date(summary.TimestampUtc));
                Fill(i, "time", summary == null ? string.Empty : PlayTime(summary.PlayTimeSeconds));
            }
        }

        private void Fill(int index, string part, string text)
        {
            var label = _tags[index].Q<Label>($"slot-{part}");
            label.userData = string.Empty;
            label.text = text;
        }

        private string RoomName(string roomId)
        {
            var room = _catalog != null ? _catalog.PlanRooms.FirstOrDefault(r => r.Id == roomId) : null;
            return UiText.Get(room != null && !string.IsNullOrEmpty(room.NameKey) ? room.NameKey : "ui.slots.somewhere");
        }

        private static string Date(string timestampUtc) =>
            DateTime.TryParse(timestampUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
                ? date.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
                : string.Empty;

        private static string PlayTime(float seconds)
        {
            var minutes = Mathf.FloorToInt(seconds / 60f);
            return UiText.Format("ui.slots.time", minutes / 60, (minutes % 60).ToString("00", CultureInfo.InvariantCulture));
        }

        private void Choose(int slot)
        {
            if (!_newGame)
            {
                Leave(flow => _ = flow.LoadGameAsync(slot));
                return;
            }

            if (HasSave(slot))
                Find<ConfirmScreen>()?.Ask("ui.confirm.overwrite", "ui.confirm.overwrite.yes", () => Leave(flow => _ = flow.StartNewGameAsync(slot)));
            else
                Leave(flow => _ = flow.StartNewGameAsync(slot));
        }

        private static void Leave(Action<IGameFlowService> go)
        {
            UIRouter.Current.CloseAll(resume: false);
            go(Services.Get<IGameFlowService>());
        }

        private void AskDelete(int slot) =>
            Find<ConfirmScreen>()?.Ask("ui.confirm.delete", "ui.confirm.delete.yes", () => _ = DeleteAsync(slot));

        private async Awaitable DeleteAsync(int slot)
        {
            try
            {
                await Services.Get<ISaveService>().DeleteAsync(slot);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SlotsScreen] Could not delete slot {slot}: {e.Message}");
                Find<ConfirmScreen>()?.Tell("ui.error.delete");
                return;
            }

            if (this == null || !IsVisible)
                return;
            Refresh();
            FocusFirst();
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(GuestBookCatalog catalog) => _catalog = catalog;
    }
}
