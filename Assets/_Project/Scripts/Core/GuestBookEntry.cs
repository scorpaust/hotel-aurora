#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>A page of the guest book (F2-03): who a guest was, or a note left by Tomás's father. Unlocked by a flag.</summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Guest Book Entry", fileName = "SO_GuestBookEntry_New")]
    public sealed class GuestBookEntry : ScriptableObject, IContentDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private GuestBookEntryKind _kind;
        [SerializeField] private string _titleKey = string.Empty;
        [SerializeField] private string _textKey = string.Empty;
        [SerializeField] private Sprite? _photo;

        [Tooltip("The page can be read once this flag is above 0.")]
        [SerializeField] private string _unlockFlag = string.Empty;

        [Tooltip("The page is there, blank, before it is unlocked (Beatriz's). Otherwise it does not show at all.")]
        [SerializeField] private bool _blankUntilUnlocked;

        public string Id => _id;
        public GuestBookEntryKind Kind => _kind;
        public string TitleKey => _titleKey;
        public string TextKey => _textKey;
        public Sprite? Photo => _photo;
        public string UnlockFlag => _unlockFlag;
        public bool BlankUntilUnlocked => _blankUntilUnlocked;

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string id, GuestBookEntryKind kind, string titleKey, string textKey, Sprite? photo, string unlockFlag, bool blankUntilUnlocked)
        {
            _id = id;
            _kind = kind;
            _titleKey = titleKey;
            _textKey = textKey;
            _photo = photo;
            _unlockFlag = unlockFlag;
            _blankUntilUnlocked = blankUntilUnlocked;
        }
    }
}
