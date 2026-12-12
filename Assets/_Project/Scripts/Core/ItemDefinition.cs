#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// A tool or key item (codespec §5.4). Lives in Core, like MemoryDefinition, because
    /// Gameplay (PickUp/Mechanism), UI (backpack) and Persistence (F1-06, by Id only) all
    /// need it. Every visible string is a localization key — never literal text.
    /// </summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Item Definition", fileName = "SO_Item_New")]
    public sealed class ItemDefinition : ScriptableObject, IContentDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _nameKey = string.Empty;
        [SerializeField] private string _descriptionKey = string.Empty;
        [SerializeField] private Sprite? _icon;
        [SerializeField] private bool _isTool;

        // What Tomás says when a Mechanism needs this item and he doesn't have it
        // (F1-05 spec item 5, e.g. "Preciso de um alicate.").
        [SerializeField] private string _missingCommentKey = string.Empty;

        public string Id => _id;
        public string NameKey => _nameKey;
        public string DescriptionKey => _descriptionKey;
        public Sprite? Icon => _icon;
        public bool IsTool => _isTool;
        public string MissingCommentKey => _missingCommentKey;

        /// <summary>Editor tooling and tests only — content is otherwise authored in the Inspector.</summary>
        public void Configure(string id, bool isTool, string nameKey, string descriptionKey, string missingCommentKey, Sprite? icon = null)
        {
            _id = id;
            _isTool = isTool;
            _nameKey = nameKey;
            _descriptionKey = descriptionKey;
            _missingCommentKey = missingCommentKey;
            _icon = icon;
        }
    }
}
