#nullable enable

using System;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>One photograph of a memory.</summary>
    [Serializable]
    public struct MemoryFragment
    {
        public string TitleKey;
        public string TextKey;
        public Sprite? Photo;
    }
}
