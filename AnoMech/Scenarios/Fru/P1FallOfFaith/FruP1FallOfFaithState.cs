using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

// Four tethers, one every ~2.5s: Fatebreaker first, then an Image at NW, N and NE. Each goes on a
// different player and is fire or lightning on its own coin flip. Each tethered player is fettered,
// charged and hit in tether order.
public sealed class FruP1FallOfFaithState
{
    public const int TetherCount = 4;
    public const int NoTether = TetherCount;
    private const float FirstTetherAt = 5f;
    private static readonly float[] TetherOffsets = [0f, 3.17f, 5.67f, 8.15f];
    private static readonly float[] HitOffsets = [13.15f, 16.2f, 18.7f, 21.2f];
    private const float FettersBeforeHit = 3.4f;
    private const float ChargeBeforeHit = 1.35f;
    public const float BowShockAfterHit = 0.31f;
    public const float ImageShowsBeforeTether = 1.15f;
    public const float FettersDuration = 3.96f;

    public static float TetherAt(int tether) => FirstTetherAt + TetherOffsets[tether];
    public static float FettersAt(int tether) => HitAt(tether) - FettersBeforeHit;
    public static float ChargeAt(int tether) => HitAt(tether) - ChargeBeforeHit;
    public static float HitAt(int tether) => FirstTetherAt + HitOffsets[tether];
    public static float BurnishedGloryAt => FirstTetherAt + 23.95f;

    private readonly PartyRole[] tethered;
    private readonly bool[] lightning = new bool[TetherCount];

    public FruP1FallOfFaithState(Rng rng, PartyRole playerRole, FruP1FallOfFaithStateOverrides overrides)
    {
        tethered = rng.Shuffle(Enum.GetValues<PartyRole>().Where(r => r != playerRole)).Take(TetherCount).ToArray();
        var playerTether = overrides.PlayerTether ?? rng.Next(Enum.GetValues<PartyRole>().Length);
        if (playerTether < TetherCount) tethered[playerTether] = playerRole;
        for (var i = 0; i < TetherCount; i++)
            lightning[i] = overrides.Lightning[i] ?? rng.NextBool();
    }

    public PartyRole Tethered(int tether) => tethered[tether];
    public bool Lightning(int tether) => lightning[tether];
    public int? TetherOf(PartyRole role) => Array.IndexOf(tethered, role) is var i and >= 0 ? i : null;

    // Fatebreaker's and the NW Image's go on the west side, the others' alternate the same way.
    public static bool West(int tether) => tether % 2 == 0;
}
