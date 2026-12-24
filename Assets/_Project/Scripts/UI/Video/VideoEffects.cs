#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aurora.UI
{
    /// <summary>
    /// Brightness and film grain (F4-05): one global Volume on Boot, for whichever camera is on screen. With
    /// nothing to change, post-processing is off and costs nothing. UI Toolkit is drawn on top, untouched.
    /// The profile is an asset with grain in it: builds leave out the effects that no profile uses.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public sealed class VideoEffects : MonoBehaviour
    {
        private Camera[] _cameras = new Camera[4];
        private Camera? _applied;
        private ISettingsService? _settings;
        private ColorAdjustments? _color;
        private FilmGrain? _grain;
        private float _grainIntensity;
        private bool _needed;

        /// <summary>Grain moves on every frame, so "reduce flashes" turns it off too.</summary>
        public static bool ShowsGrain(ISettingsService settings) => settings.FilmGrain && !settings.ReduceFlashes;

        private void Start()
        {
            // .profile is a copy of its own: the asset never changes.
            var profile = GetComponent<Volume>().profile;
            profile.TryGet(out _color);
            if (profile.TryGet<FilmGrain>(out var grain))
            {
                _grain = grain;
                _grainIntensity = grain.intensity.value;
            }
        }

        private void OnDestroy()
        {
            if (_settings != null)
                _settings.Changed -= Apply;
            if (_applied != null)
                _applied.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        }

        // LateUpdate: after rooms and cutscenes have switched their cameras.
        private void LateUpdate()
        {
            if (_settings == null)
            {
                if (!Services.TryGet<ISettingsService>(out var settings))
                    return;
                _settings = settings;
                settings.Changed += Apply;
                Apply();
            }

            var top = _needed ? TopCamera() : null;
            if (top == _applied)
                return;
            if (_applied != null)
                _applied.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            if (top != null)
                top.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            _applied = top;
        }

        private void Apply()
        {
            var brightness = _settings!.Brightness;
            var grain = ShowsGrain(_settings);
            if (_color != null)
                _color.postExposure.Override(Brightness.ToExposure(brightness));
            if (_grain != null)
                _grain.intensity.Override(grain ? _grainIntensity : 0f);
            _needed = grain || !Brightness.IsNeutral(brightness);
        }

        /// <summary>The one drawn last covers the others: only that one needs the effects.</summary>
        private Camera? TopCamera()
        {
            if (Camera.allCamerasCount > _cameras.Length)
                _cameras = new Camera[Camera.allCamerasCount];
            var count = Camera.GetAllCameras(_cameras);
            Camera? top = null;
            for (var i = 0; i < count; i++)
            {
                if (_cameras[i].targetTexture == null && (top == null || _cameras[i].depth > top.depth))
                    top = _cameras[i];
            }

            return top;
        }
    }
}
