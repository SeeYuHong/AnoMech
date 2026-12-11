using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;

namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

// Tanks and melee take the Usurper opposite the blue mirror, healers and ranged the blue mirror;
// then the melee take the red mirror she is dragged to and the others the other red one.
public sealed class FruP2MirrorMirrorJpAi : IScenarioAi<FruP2MirrorMirrorState>
{
    public string Name => "JP · Mana";
    public string Group => "JP";

    private const float Reaction = 0.5f;
    // Spots are in degrees clockwise from the direction into the arena from the boss or mirror.
    private const float BossGroupDistance = 2.5f;
    // Inside the donut's 4y hole and the arena's 20y edge.
    private const float MirrorGroupDistance = 3.1f;

    private static readonly Dictionary<PartyRole, float> AroundBoss = new()
    {
        [PartyRole.MainTank] = 65f, [PartyRole.MeleeDpsA] = 135f,
        [PartyRole.MeleeDpsB] = -130f, [PartyRole.OffTank] = -70f,
    };

    private static readonly Dictionary<PartyRole, float> AroundBlue = new()
    {
        [PartyRole.RegenHealer] = -70f, [PartyRole.PhysRangedDps] = -35f,
        [PartyRole.CasterDps] = 35f, [PartyRole.ShieldHealer] = 70f,
    };

    // Drawn with the other red mirror clockwise of the boss's one; mirrored when it isn't. The
    // other red mirror lies 45° off the way in, so the cones leave a wide gap there.
    private static readonly Dictionary<PartyRole, float> AroundRed = new()
    {
        [PartyRole.MainTank] = 55f, [PartyRole.MeleeDpsA] = 20f,
        [PartyRole.MeleeDpsB] = -17f, [PartyRole.OffTank] = -72f,
        [PartyRole.RegenHealer] = -55f, [PartyRole.PhysRangedDps] = -20f,
        [PartyRole.CasterDps] = 17f, [PartyRole.ShieldHealer] = 72f,
    };

    // Banish spots (east, north) with the boss's red mirror at SE and the other at SW.
    private static readonly Dictionary<PartyRole, Vector2> PairSpots = new()
    {
        [PartyRole.MainTank] = new(15.1f, -3.95f), [PartyRole.MeleeDpsA] = new(15.1f, -4.6f),
        [PartyRole.OffTank] = new(9.2f, -12.5f), [PartyRole.MeleeDpsB] = new(9.2f, -11.85f),
        [PartyRole.RegenHealer] = new(-5f, -3.6f), [PartyRole.PhysRangedDps] = new(-5f, -4.25f),
        [PartyRole.ShieldHealer] = new(-4.9f, -13.4f), [PartyRole.CasterDps] = new(-4.9f, -12.75f),
    };

    private static readonly Dictionary<PartyRole, Vector2> SpreadSpots = new()
    {
        [PartyRole.MainTank] = new(15.7f, -6.1f), [PartyRole.MeleeDpsA] = new(8.9f, -1.4f),
        [PartyRole.OffTank] = new(10.6f, -13.9f), [PartyRole.MeleeDpsB] = new(3.8f, -8.8f),
        [PartyRole.RegenHealer] = new(-5f, -3.6f), [PartyRole.PhysRangedDps] = new(-15.2f, -4f),
        [PartyRole.ShieldHealer] = new(-4.3f, -13.4f), [PartyRole.CasterDps] = new(-11.75f, -13.4f),
    };
    private const int CanonicalBossRed = 3;

    private FruP2MirrorMirrorState state = null!;

    public void Run(FruP2MirrorMirrorState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        ai.Move(0.3f, () => ByRole(StartSpot), arrivalTime: MirrorsShowAt);
        ai.Move(MirrorsShowAt + Reaction, () => ByRole(FirstSpot), arrivalTime: ScytheKickAt + 3f);
        ai.Move(FirstProteansAt + ProteanImpactDelay + 0.2f, () => ByRole(SecondSpot), arrivalTime: RedProteansAt - 2f);
        ai.Move(RedProteansAt + ProteanImpactDelay + 0.2f, () => ByRole(BanishSpot), arrivalTime: BanishAt - 1f);
    }

    private static readonly PartyRole[] Clock =
    [
        PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.ShieldHealer, PartyRole.CasterDps,
        PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.RegenHealer, PartyRole.PhysRangedDps,
    ];

    private static Vector3 StartSpot(PartyRole role)
        => Edge(Array.IndexOf(Clock, role), 3f);

    private static bool Melee(PartyRole role) => AroundBoss.ContainsKey(role);

    private Vector3 FirstSpot(PartyRole role) => Melee(role)
        ? Around(Edge(state.Opposite, FruP2MirrorMirrorScenario.FirstBossRadius), state.Blue, AroundBoss[role], BossGroupDistance)
        : Around(Edge(state.Blue, MirrorRadius), (state.Blue + Spots / 2) % Spots, AroundBlue[role], MirrorGroupDistance);

    private bool OtherRedClockwise => (state.OtherRed - state.BossRed + Spots) % Spots < Spots / 2;

    private Vector3 SecondSpot(PartyRole role)
    {
        var red = Melee(role) ? state.BossRed : state.OtherRed;
        var angle = AroundRed[role] * (OtherRedClockwise ? 1f : -1f);
        return Around(Edge(red, MirrorRadius), (red + Spots / 2) % Spots, angle, MirrorGroupDistance);
    }

    private Vector3 BanishSpot(PartyRole role)
    {
        var drawn = (state.Pairs ? PairSpots : SpreadSpots)[role];
        var bearing = MathF.Atan2(drawn.X, drawn.Y);
        if (!OtherRedClockwise) bearing = 2f * Bearing(CanonicalBossRed) - bearing;
        bearing += Bearing(state.BossRed) - Bearing(CanonicalBossRed);
        var r = drawn.Length();
        return new Vector3(r * MathF.Sin(bearing), 0, -r * MathF.Cos(bearing));
    }

    // `distance` from `centre`, `degrees` clockwise of the bearing of edge spot `facing`.
    private static Vector3 Around(Vector3 centre, int facing, float degrees, float distance)
    {
        var bearing = Bearing(facing) + degrees * MathF.PI / 180f;
        return centre + new Vector3(distance * MathF.Sin(bearing), 0, -distance * MathF.Cos(bearing));
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

    private static IAiMove ByRole(Func<PartyRole, Vector3> at) => ByRole(role => (Vector3?)at(role));
}
