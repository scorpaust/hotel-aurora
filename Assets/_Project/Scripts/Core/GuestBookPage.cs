#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>One selectable thing in the guest book, as it should look right now.</summary>
    public readonly struct GuestBookPage
    {
        public GuestBookPage(string id, string titleKey, string textKey, Sprite? photo, bool isUnlocked)
        {
            Id = id;
            TitleKey = titleKey;
            TextKey = textKey;
            Photo = photo;
            IsUnlocked = isUnlocked;
        }

        public string Id { get; }
        public string TitleKey { get; }
        public string TextKey { get; }
        public Sprite? Photo { get; }

        /// <summary>False = an empty space: a photograph still missing or a page left blank.</summary>
        public bool IsUnlocked { get; }
    }
}
