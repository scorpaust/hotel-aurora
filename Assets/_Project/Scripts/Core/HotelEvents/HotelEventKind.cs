namespace Aurora.Core
{
    /// <summary>The living hotel's base events (F3-03). Order is the tie-break when two are equally due.</summary>
    public enum HotelEventKind
    {
        Bell,
        Voices,
        Mirror,
        ChangingCorridor,
        FoldingStair,
        FearfulLift,
        CollapsingRoom
    }
}
