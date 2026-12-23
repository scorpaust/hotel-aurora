#nullable enable

using System;
using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The UI scale of the options (F4-02). Each panel grows only while what it draws still fits the
    /// screen: the HUD all the way, full screens as far as their frame allows.
    /// </summary>
    public sealed class UiScaler : MonoBehaviour
    {
        private static readonly Vector2Int Reference = new(1920, 1080);

        [Serializable]
        public struct Entry
        {
            public PanelSettings Panel;

            [Tooltip("What must always fit, in pixels at 1080p.")]
            public Vector2 Needs;
        }

        [SerializeField] private Entry[] _panels = Array.Empty<Entry>();

        private ISettingsService? _settings;
        private Vector2Int _screen;

        private void Update()
        {
            if (_settings == null)
            {
                if (!Services.TryGet<ISettingsService>(out var settings))
                    return;
                _settings = settings;
                settings.Changed += Apply;
                Apply();
            }
            else if (_screen.x != Screen.width || _screen.y != Screen.height)
            {
                Apply();
            }
        }

        // The panels are assets: in the Editor they would keep the last scale after leaving Play mode.
        private void OnDestroy()
        {
            if (_settings != null)
                _settings.Changed -= Apply;
            foreach (var entry in _panels)
            {
                if (entry.Panel != null)
                    entry.Panel.referenceResolution = Reference;
            }
        }

        private void Apply()
        {
            _screen = new Vector2Int(Screen.width, Screen.height);
            foreach (var entry in _panels)
            {
                if (entry.Panel == null)
                    continue;
                var scale = Fit(_settings!.UiScale, _screen, entry.Needs);
                var resolution = new Vector2Int(Mathf.RoundToInt(Reference.x / scale), Mathf.RoundToInt(Reference.y / scale));
                if (entry.Panel.referenceResolution != resolution)
                    entry.Panel.referenceResolution = resolution;
            }
        }

        /// <summary>The scale wanted, or the largest that still leaves <paramref name="needs"/> on screen (never below normal for that reason).</summary>
        public static float Fit(float wanted, Vector2 screen, Vector2 needs)
        {
            if (wanted <= 1f || screen.x <= 0f || screen.y <= 0f)
                return wanted;
            // The panels' own rule: scale with the screen, halfway between its width and its height.
            var normal = Mathf.Sqrt(screen.x / Reference.x * (screen.y / Reference.y));
            var room = Mathf.Min(screen.x / normal / needs.x, screen.y / normal / needs.y);
            return Mathf.Clamp(wanted, 1f, Mathf.Max(1f, room));
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(Entry[] panels) => _panels = panels;
    }
}
