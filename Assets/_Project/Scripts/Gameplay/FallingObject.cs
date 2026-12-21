#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Something on a shelf that Tomás can knock over (F3-01 spec item 3, "objetos que caem"): a
    /// loud noise that sends enemies to look at the object, not at him. Falls once.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class FallingObject : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _verbKey = "interact.knock";
        [SerializeField] private float _noiseRadius = 6f;
        [SerializeField] private Transform? _visual;
        [SerializeField] private Vector2 _fallOffset = new(0.3f, -0.9f);
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _fallClip;

        public string VerbKey => _verbKey;
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => 0;
        public bool HasFallen { get; private set; }

        public bool CanInteract(InteractionContext context) => !HasFallen;

        public void Interact(InteractionContext context)
        {
            if (HasFallen)
                return;

            HasFallen = true;
            if (_visual != null)
            {
                _visual.localPosition += (Vector3)_fallOffset;
                _visual.localRotation = Quaternion.Euler(0f, 0f, -80f);
            }

            if (_audio != null && _fallClip != null)
                _audio.PlayOneShot(_fallClip);
            if (Services.TryGet<NoiseSystem>(out var noise))
                noise.Emit(new Noise(transform.position, _noiseRadius, NoiseKind.Loud));
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(Transform visual, AudioSource audio, AudioClip? fallClip)
        {
            _visual = visual;
            _audio = audio;
            _fallClip = fallClip;
        }
    }
}
