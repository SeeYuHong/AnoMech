namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

// User-forced rolls for FruP2MirrorMirrorState; null leaves a field randomized.
public sealed class FruP2MirrorMirrorStateOverrides
{
    // 0-7: the blue mirror's edge spot, clockwise from north.
    public int? BlueSpot { get; set; }
    // Index into FruP2MirrorMirrorState.RedOffsets: where the red pair sits from the blue mirror.
    public int? RedLayout { get; set; }
    public bool? Pairs { get; set; }
}
