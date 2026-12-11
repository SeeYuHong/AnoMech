using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P1FallOfFaith.FruP1FallOfFaithState;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

public sealed class FruP1FallOfFaithJpAi : IScenarioAi<FruP1FallOfFaithState>
{
    public string Name => "JP · Mana";
    public string Group => "JP";

    private static readonly PartyRole[] Conga =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    private const float CongaZ = 4.95f;
    private const float CongaSpacing = 2.33f;
    private const float InnerX = 5.75f;
    private const float OuterX = 8.46f;
    private const float StackX = 9.6f;
    private const float SpreadZ = 2.54f;
    private const float TetherReaction = 1f;
    private const float SwapAfterHit = 0.45f;

    private FruP1FallOfFaithState state = null!;
    private List<PartyRole> westJoiners = [];
    private List<PartyRole> eastJoiners = [];

    public void Run(FruP1FallOfFaithState stateParam, SimWorld world)
    {
        state = stateParam;
        var joiners = Conga.Where(role => state.TetherOf(role) == null).ToList();
        westJoiners = joiners.Take(2).ToList();
        eastJoiners = joiners.Skip(2).ToList();

        var ai = new AiManager(world);
        ai.Move(0.3f, () => ByRole(CongaSpot), arrivalTime: TetherAt(0) - 0.5f);
        for (var tether = 0; tether < TetherCount; tether++)
        {
            var t = tether;
            ai.Move(TetherAt(t) + TetherReaction, () => ByRole(role => role == state.Tethered(t) ? SetupSpot(role, t % 2) : null));
        }
        ai.Move(TetherAt(TetherCount - 1) + TetherReaction, () => ByRole(role => state.TetherOf(role) == null ? SetupSpot(role, WestJoiner(role) ? 0 : 1) : null));
        for (var first = 0; first < 2; first++)
        {
            var next = first + 2;
            ai.Move(HitAt(first) + BowShockAfterHit + SwapAfterHit, () => ByRole(role => OnSide(role, West(next)) ? SetupSpot(role, next) : null),
                arrivalTime: FettersAt(next) - 0.3f);
        }
    }

    private static Vector3? CongaSpot(PartyRole role)
        => new Vector3((Array.IndexOf(Conga, role) - 3.5f) * CongaSpacing, 0, CongaZ);

    private bool WestJoiner(PartyRole role) => westJoiners.Contains(role);

    private bool OnSide(PartyRole role, bool west)
        => state.TetherOf(role) is { } t ? West(t) == west : WestJoiner(role) == west;

    // The partner tether on the same side: 1st with 3rd, 2nd with 4th.
    private static int Partner(int tether) => (tether + 2) % TetherCount;

    // Where a player on `tether`'s side stands for that tether's hit. The struck player stands
    // inside; for lightning the other three spread around them, for fire they stack behind.
    private Vector3? SetupSpot(PartyRole role, int tether)
    {
        var side = West(tether) ? -1f : 1f;
        if (role == state.Tethered(tether)) return new Vector3(side * InnerX, 0, 0);
        if (!state.Lightning(tether)) return new Vector3(side * StackX, 0, 0);
        if (role == state.Tethered(Partner(tether))) return new Vector3(side * OuterX, 0, 0);
        var joiners = West(tether) ? westJoiners : eastJoiners;
        var north = joiners.IndexOf(role) == 0;
        return new Vector3(side * InnerX, 0, north ? -SpreadZ : SpreadZ);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
