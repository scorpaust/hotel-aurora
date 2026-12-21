#nullable enable

using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// What Tomás walks on (F3-01): old wood that creaks, broken glass that crunches. Multiplies
    /// how far his steps carry; glass makes every step alarming. Its own footstep sounds replace
    /// the default ones while he is on it.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class FloorSurface : MonoBehaviour
    {
        [SerializeField] private float _noiseMultiplier = 1.5f;
        [SerializeField] private bool _alarming;
        [Tooltip("Step volume here: a creaking floor must sound louder than the ordinary one.")]
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;
        [SerializeField] private AudioClip[] _steps = System.Array.Empty<AudioClip>();

        public float NoiseMultiplier => _noiseMultiplier;
        public bool IsAlarming => _alarming;
        public AudioClip[] Steps => _steps;
        public float Volume => _volume;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        /// <summary>Editor tooling only.</summary>
        public void Configure(float noiseMultiplier, bool alarming, AudioClip[] steps, float volume)
        {
            _volume = volume;
            _noiseMultiplier = noiseMultiplier;
            _alarming = alarming;
            _steps = steps;
        }
    }
}
