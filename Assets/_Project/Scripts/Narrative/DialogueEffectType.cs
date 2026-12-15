#nullable enable

namespace Aurora.Narrative
{
    public enum DialogueEffectType
    {
        SetFlag,
        GiveItem,
        RaiseEvent,

        /// <summary>Needs the CutscenePlayer (F4-04); until then it only logs a warning.</summary>
        StartTimeline
    }
}
