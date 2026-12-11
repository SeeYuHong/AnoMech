using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P2MirrorMirror;

public sealed class FruP2MirrorMirrorScenario : IScenario
{
    public string Name => "Mirror, Mirror";
    public IPhase Phase => FruZone.P2;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP2MirrorMirrorJpAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruP2MirrorMirrorSettingsWindow settingsWindow = new();

    // Where the tanks hold the Usurper: opposite the blue mirror, then by the boss-side red one.
    // UNVERIFIED: retail pulls hold her 7-10y out first and ~10y out for Banish; the strat doesn't say.
    public const float FirstBossRadius = 8f;
    public const float SecondBossRadius = 12f;
    private const float BossWalkSpeed = 6f;
    private static readonly float FirstBossWalkAt = At(5.5f);
    private static readonly float SecondBossWalkAt = At(19.5f);

    private SimWorld world = null!;
    private FruP2MirrorMirrorState state = null!;
    private SimEnemy? usurper, blue, redA, redB;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP2MirrorMirrorState(world.Rng, settingsWindow.Overrides);
        blue = redA = redB = null;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP2MirrorMirrorState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnUsurper);
        world.Events.Add(0.6f, () => usurper?.SetModelState(4));
        world.Events.Add(0.6f, () => usurper?.AddStatus(TransfigurationStatus, statusParam: UsurperLightTransformation));
        world.Events.Add(MirrorMirrorAt, () => usurper?.Cast(ActionId.MirrorMirror, animationLock: 2.1f));
        world.Events.Add(MirrorsPlacedAt, SpawnMirrors);
        world.Events.Add(MirrorsShowAt, ShowMirrors);
        world.Events.Add(FirstBossWalkAt, () => WalkUsurper(Edge(state.Opposite, FirstBossRadius)));
        world.Events.Add(ScytheKickAt, () => usurper?.VoiceLine(VoiceLineId.ScytheKick));
        world.Events.Add(ScytheKickAt, () => usurper?.Cast(Actions.ScytheKick));
        world.Events.Add(RedsReadyAt, () => SetMirrors([state.RedA, state.RedB], MapEffect.MirrorRedReady));
        world.Events.Add(BlueFiresAt, () => blue?.Cast(Actions.ReflectedScytheKickBlue));
        world.Events.Add(BlueFiresAt, () => redA?.Cast(Actions.ReflectedScytheKickRed));
        world.Events.Add(BlueFiresAt, () => redB?.Cast(Actions.ReflectedScytheKickRed));
        world.Events.Add(FirstProteansAt, () => HouseOfLight(usurper?.Position ?? Vector3.Zero, usurper));
        world.Events.Add(FirstProteansAt, () => HouseOfLight(Edge(state.Blue, MirrorRadius), blue));
        world.Events.Add(BlueHidesAt, () => SetMirrors([state.Blue], MapEffect.MirrorHide));
        world.Events.Add(SecondBossWalkAt, () => WalkUsurper(Edge(state.BossRed, SecondBossRadius)));
        world.Events.Add(RedProteansAt, () => HouseOfLight(Edge(state.RedA, MirrorRadius), redA));
        world.Events.Add(RedProteansAt, () => HouseOfLight(Edge(state.RedB, MirrorRadius), redB));
        world.Events.Add(BanishCastAt, () => usurper?.Cast(state.Pairs ? ActionId.BanishPairsCast : ActionId.BanishSpreadCast, animationLock: 3.1f));
        world.Events.Add(BanishCastAt, () => usurper?.VoiceLine(VoiceLineId.Banish));
        world.Events.Add(RedsHideAt, () => SetMirrors([state.RedA, state.RedB], MapEffect.MirrorHide));
        world.Events.Add(BanishAt, Banish);
    }

    private void SpawnUsurper()
    {
        usurper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP2,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            ModelCharaId: ModelCharaId.UsurperLight,
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.UsurperP2));
    }

    // Retail's mirrors are drawn by the arena's MapEffects; these unnamed actors only cast.
    // UNVERIFIED whether 17825 draws a model of its own: retail spawns them at the centre unseen.
    private void SpawnMirrors()
    {
        blue = SpawnMirror(state.Blue);
        redA = SpawnMirror(state.RedA);
        redB = SpawnMirror(state.RedB);
    }

    private SimEnemy? SpawnMirror(int spot) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.MirrorMirrorMirror,
        NameId: BNpcNameId.MirrorMirrorMirror,
        Level: Level,
        EnemyList: EnemyListMode.Never,
        Placement: new Placement(Edge(spot, MirrorRadius), 0f).Face(Vector3.Zero)));

    private void ShowMirrors()
    {
        SetMirrors([state.Blue], MapEffect.MirrorBlueShow);
        SetMirrors([state.RedA, state.RedB], MapEffect.MirrorRedShow);
    }

    private void SetMirrors(int[] spots, uint effect)
    {
        foreach (var spot in spots) world.Map.AddEffect(effect, (byte)(MapEffect.MirrorNorthSlot + spot));
    }

    private void WalkUsurper(Vector3 to)
        => usurper?.MoveTo(to, BossWalkSpeed, new Placement(to, 0f).Face(Vector3.Zero).Rotation);

    // A cone at each of the four party members nearest the source.
    private void HouseOfLight(Vector3 source, SimEnemy? caster)
    {
        var baits = world.Party.ActiveMembers().OrderBy(m => Vector3.DistanceSquared(m.Position, source)).Take(4).ToList();
        foreach (var bait in baits)
            caster?.CastFromHelper(Actions.HouseOfLightDiamondDust, at: new Placement(source, 0f).Face(bait.Position));
    }

    // Pairs go on all supports or all DPS; spreads on everyone.
    private void Banish()
    {
        var targets = (state.Pairs
            ? world.Party.ActiveMembers().Where(m => m is ISimPartyMember p && p.Role.IsDps() != state.SupportPairs)
            : world.Party.ActiveMembers()).ToList();
        foreach (var target in targets)
            usurper?.CastFromHelper(state.Pairs ? Actions.BanishPairs : Actions.BanishSpread, target, at: new Placement(Vector3.Zero, 0f));
    }
}
