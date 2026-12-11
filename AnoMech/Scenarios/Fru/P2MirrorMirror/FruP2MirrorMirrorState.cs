using System;
using System.Numerics;

namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

// One blue and two red mirrors on the edge's eight spots, the reds 90° apart. The blue mirror
// copies the Usurper's Scythe Kick and House of Light at once; the reds copy them ten seconds later.
// Banish III after is pairs or spread.
public sealed class FruP2MirrorMirrorState
{
    public const int Spots = 8;
    public const float MirrorRadius = 20f;

    public const float MirrorMirrorAt = 2f;
    public static float At(float sinceMirrorMirror) => MirrorMirrorAt + sinceMirrorMirror;
    public static readonly float MirrorsPlacedAt = At(4.65f);
    public static readonly float MirrorsShowAt = At(5.04f);
    public static readonly float ScytheKickAt = At(11.15f);
    public static readonly float BlueFiresAt = At(17.2f);
    public static readonly float RedsReadyAt = At(17.11f);
    public static readonly float FirstProteansAt = At(17.87f);
    public static readonly float BlueHidesAt = At(19.21f);
    public static readonly float RedProteansAt = At(27.84f);
    public static readonly float BanishCastAt = At(28.29f);
    public static readonly float RedsHideAt = At(29.23f);
    public static readonly float BanishAt = At(33.3f);
    public const float ProteanImpactDelay = 0.62f;

    // UNVERIFIED: three pulls show the red pair one, two and seven spots clockwise of the blue
    // mirror; the others are assumed possible too. Each entry is the first red's offset; the
    // second is two spots further.
    public static readonly int[] RedOffsets = [1, 2, 3, 4, 5, 7];

    public int Blue { get; }
    public int RedA { get; }
    public int RedB { get; }
    public bool Pairs { get; }
    public bool SupportPairs { get; }

    public FruP2MirrorMirrorState(Rng rng, FruP2MirrorMirrorStateOverrides overrides)
    {
        Blue = overrides.BlueSpot ?? rng.Next(Spots);
        var offset = RedOffsets[overrides.RedLayout ?? rng.Next(RedOffsets.Length)];
        RedA = (Blue + offset) % Spots;
        RedB = (Blue + offset + 2) % Spots;
        Pairs = overrides.Pairs ?? rng.NextBool();
        SupportPairs = rng.NextBool();
    }

    public int Opposite => (Blue + Spots / 2) % Spots;

    // The red mirror the tanks drag the Usurper to: the nearer one to the spot opposite the blue
    // mirror, or the clockwise one when both are as near.
    public int BossRed => Gap(RedA) != Gap(RedB) ? (Gap(RedA) < Gap(RedB) ? RedA : RedB) : Clockwise(RedA) ? RedA : RedB;
    public int OtherRed => BossRed == RedA ? RedB : RedA;

    private int Gap(int spot) => Math.Min(Mod(spot - Opposite), Mod(Opposite - spot));
    private bool Clockwise(int spot) => Mod(spot - Opposite) is > 0 and < Spots / 2;
    private static int Mod(int v) => ((v % Spots) + Spots) % Spots;

    public static float Bearing(int spot) => spot * MathF.PI / 4f;

    // Scenario-local XZ: north is -Z, east +X.
    public static Vector3 Edge(int spot, float radius)
        => new(radius * MathF.Sin(Bearing(spot)), 0, -radius * MathF.Cos(Bearing(spot)));
}
