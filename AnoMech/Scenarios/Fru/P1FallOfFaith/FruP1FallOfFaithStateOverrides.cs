namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

// User-forced rolls for FruP1FallOfFaithState; null leaves a field randomized.
public sealed class FruP1FallOfFaithStateOverrides
{
    // 0-3: which tether the player takes; 4: none.
    public int? PlayerTether { get; set; }
    // One per tether, in order: true = lightning, false = fire.
    public bool?[] Lightning { get; } = new bool?[FruP1FallOfFaithState.TetherCount];
}
