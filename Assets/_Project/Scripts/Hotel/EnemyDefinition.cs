#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Hotel
{
    [CreateAssetMenu(menuName = "Aurora/Content/Enemy Definition", fileName = "SO_NewEnemy")]
    public sealed class EnemyDefinition : ScriptableObject, IContentDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField] private RuntimeAnimatorController? _animatorController;
        [SerializeField] private Sprite? _previewSprite;
        [SerializeField] private EnemyDifficulty _difficulty = EnemyDifficulty.Medium;

        [Tooltip("Visual prop the lantern reveals as this enemy's human identity. Never a combat weapon.")]
        [SerializeField] private Sprite? _identityProp;

        [Header("Behaviour (F3-01)")]
        [Tooltip("Patrol speed, units per second.")]
        [SerializeField] private float _moveSpeed = 1.4f;
        [SerializeField] private float _searchSpeed = 1.8f;
        [SerializeField] private PerceptionSettings _perception = new();

        public string Id => _id;
        public string DisplayName => _displayName;
        public RuntimeAnimatorController? AnimatorController => _animatorController;
        public Sprite? PreviewSprite => _previewSprite;
        public EnemyDifficulty Difficulty => _difficulty;
        public Sprite? IdentityProp => _identityProp;
        public float MoveSpeed => _moveSpeed;
        public float SearchSpeed => _searchSpeed;
        public PerceptionSettings Perception => _perception;

        /// <summary>Editor tooling only.</summary>
        public void ConfigureStealth(string id, float moveSpeed, float searchSpeed)
        {
            _id = id;
            _displayName = id;
            _moveSpeed = moveSpeed;
            _searchSpeed = searchSpeed;
        }
    }
}
