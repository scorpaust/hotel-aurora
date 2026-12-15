#nullable enable

using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aurora.Gameplay
{
    /// <summary>
    /// How Beatriz looks (F2-02): pose, gentle bobbing, translucency, and ghostly sparks. The
    /// game is in greys, so the lantern does not give her skin colour: it makes her solid.
    /// Driven by BeatrizController.
    /// </summary>
    public sealed class BeatrizVisual : MonoBehaviour
    {
        public enum Pose
        {
            Float,
            Point,
            Human
        }

        [SerializeField] private SpriteRenderer _renderer = null!;
        [SerializeField] private ParticleSystem? _sparks;
        [SerializeField] private Light2D? _glow;
        [SerializeField] private float _glowIntensity = 0.45f;
        [SerializeField] private Sprite? _float;
        [SerializeField] private Sprite? _point;
        [SerializeField] private Sprite? _human;

        [SerializeField, Range(0f, 1f)] private float _ghostAlpha = 0.85f;
        [SerializeField] private float _alphaPerSecond = 3f;
        [SerializeField] private float _bobHeight = 0.03f;
        [SerializeField] private float _bobHz = 0.5f;

        private float _alpha;
        private float _bobBlend = 1f;
        private float _time;

        public float Alpha => _alpha;

        /// <summary>Starts invisible and fades in: after a warp she materialises instead of popping.</summary>
        public void Reappear() => _alpha = 0f;

        public void Tick(Pose pose, bool facingRight, bool hidden, float fading01, float deltaTime)
        {
            _time += deltaTime;

            var sprite = pose switch
            {
                Pose.Point => _point,
                Pose.Human => _human,
                _ => _float
            };
            if (sprite != null && _renderer.sprite != sprite)
                _renderer.sprite = sprite;
            _renderer.flipX = !facingRight;

            var wanted = hidden ? 0f : (pose == Pose.Human ? 1f : _ghostAlpha) * (1f - Mathf.Clamp01(fading01));
            _alpha = Mathf.MoveTowards(_alpha, wanted, _alphaPerSecond * deltaTime);
            var color = _renderer.color;
            color.a = _alpha;
            _renderer.color = color;

            if (_glow != null)
                _glow.intensity = _glowIntensity * _alpha;

            // A living girl stands still; a ghost never quite does.
            _bobBlend = Mathf.MoveTowards(_bobBlend, pose == Pose.Human ? 0f : 1f, 4f * deltaTime);
            var bob = Mathf.Sin(_time * _bobHz * 2f * Mathf.PI) * _bobHeight * _bobBlend;
            _renderer.transform.localPosition = new Vector3(0f, bob, 0f);

            if (_sparks != null)
            {
                var emission = _sparks.emission;
                emission.enabled = !hidden && pose != Pose.Human && fading01 < 1f;
            }
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(SpriteRenderer target, ParticleSystem? sparks, Light2D? glow, Sprite? floating, Sprite? pointing, Sprite? human)
        {
            _renderer = target;
            _sparks = sparks;
            _glow = glow;
            _float = floating;
            _point = pointing;
            _human = human;
        }
    }
}
