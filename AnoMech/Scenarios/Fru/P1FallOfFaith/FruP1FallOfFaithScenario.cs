using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1FallOfFaith.FruP1FallOfFaithState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

public sealed class FruP1FallOfFaithScenario : IScenario
{
    public string Name => "Fall of Faith";
    public IPhase Phase => FruZone.P1;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP1FallOfFaithJpAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruP1FallOfFaithSettingsWindow settingsWindow = new();

    private static readonly Vector3[] ImageSpots = [new(-14.14f, 0, -14.14f), new(0, 0, -20f), new(14.14f, 0, -14.14f)];
    private const float ImageHidesAfterHit = 2.5f;
    private const float ChargeArrives = 0.6f;
    // How far short of its target a charge stops.
    private const float ChargeStopsShort = 1f;
    private const ushort FettersParam = 200;

    private SimWorld world = null!;
    private FruP1FallOfFaithState state = null!;
    private SimEnemy? fatebreaker;
    private readonly SimEnemy?[] images = new SimEnemy?[ImageSpots.Length];
    private readonly SimTether?[] tethers = new SimTether?[TetherCount];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP1FallOfFaithState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        Array.Clear(images);
        Array.Clear(tethers);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP1FallOfFaithState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnActors);
        for (var tether = 0; tether < TetherCount; tether++)
        {
            var t = tether;
            if (t > 0) world.Events.Add(TetherAt(t) - ImageShowsBeforeTether, () => ShowImage(t - 1));
            world.Events.Add(TetherAt(t), () => Tether(t));
            world.Events.Add(TetherAt(t) + 0.05f, () => Charger(t)?.Cast(t == 0 ? ActionId.FallOfFaith : ActionId.FallOfFaithImage, animationLock: 1.1f));
            world.Events.Add(FettersAt(t), () => Fetters(t));
            world.Events.Add(ChargeAt(t), () => Charge(t));
            world.Events.Add(ChargeAt(t) + ChargeArrives, () => ChargeArrive(t));
            world.Events.Add(HitAt(t), () => Hit(t));
            if (state.Lightning(t)) world.Events.Add(HitAt(t) + BowShockAfterHit, () => BowShock(t));
            if (t > 0) world.Events.Add(HitAt(t) + ImageHidesAfterHit, () => images[t - 1]?.PlayActionTimeline(TimelineId.ImageHide));
        }
        world.Events.Add(BurnishedGloryAt - 1f, () => fatebreaker?.SetPosition(new Placement(Vector3.Zero, MathF.PI)));
        world.Events.Add(BurnishedGloryAt - 1f, () => fatebreaker?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(BurnishedGloryAt, () => fatebreaker?.Cast(Actions.BurnishedGlory));
    }

    private void SpawnActors()
    {
        fatebreaker = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Fatebreaker,
            NameId: BNpcNameId.Fatebreaker,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, MathF.PI)));
        for (var i = 0; i < ImageSpots.Length; i++)
            images[i] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.FatebreakersImage,
                NameId: BNpcNameId.FatebreakersImage,
                Level: Level,
                EnemyList: EnemyListMode.Never,
                Visibility: SpawnVisibility.HiddenUntilShown,
                Placement: new Placement(ImageSpots[i], 0f).Face(Vector3.Zero)));
    }

    private SimEnemy? Charger(int tether) => tether == 0 ? fatebreaker : images[tether - 1];

    private SimCharacter? Target(int tether) => world.Party.Get(state.Tethered(tether)) is { } member && member.IsAlive() ? member : null;

    private void ShowImage(int image) => images[image]?.PlayActionTimeline(TimelineId.ImageShow);

    private void Tether(int tether)
    {
        if (Target(tether) is not { } target) return;
        var duration = HitAt(tether) - TetherAt(tether);
        tethers[tether] = world.Tether(Charger(tether), target,
            state.Lightning(tether) ? TetherId.FallOfFaithLightning : TetherId.FallOfFaithFire, duration);
        target.AddStatus(StatusId.Prey, duration);
    }

    private void Fetters(int tether)
    {
        if (Target(tether) is not { } target) return;
        Charger(tether)?.Cast(ActionId.FloatingFetters, target);
        target.AddStatus(StatusId.FloatingFetters, FettersDuration, statusParam: FettersParam);
    }

    private void Charge(int tether)
    {
        if (Target(tether) is not { } target) return;
        Charger(tether)?.Cast(tether == 0 ? ActionId.SolemnCharge : ActionId.SolemnChargeImage, target, animationLock: 1.1f);
    }

    private void ChargeArrive(int tether)
    {
        if (Charger(tether) is not { } charger || Target(tether) is not { } target) return;
        var from = charger.Position;
        var to = target.Position;
        var stop = Vector3.Distance(from, to) > ChargeStopsShort ? to - Vector3.Normalize(to - from) * ChargeStopsShort : from;
        charger.SetPosition(new Placement(stop, 0f).Face(to));
    }

    private IEnumerable<SimCharacter> NearestOthers(SimCharacter target)
        => world.Party.ActiveMembers().Where(m => m != target)
            .OrderBy(m => Vector2.DistanceSquared(new(m.Position.X, m.Position.Z), new(target.Position.X, target.Position.Z)));

    // Fire is shared in a cone toward the nearest player; lightning hits the tethered player alone.
    private void Hit(int tether)
    {
        tethers[tether]?.Despawn();
        tethers[tether] = null;
        if (Target(tether) is not { } target) return;
        target.RemoveStatus(StatusId.Prey);
        var at = new Placement(target.Position, 0f);
        if (state.Lightning(tether))
            Charger(tether)?.CastFromHelper(Actions.Sinsmite, target, at: at);
        else if (NearestOthers(target).FirstOrDefault() is { } nearest)
            Charger(tether)?.CastFromHelper(Actions.Sinblaze, at: at.Face(nearest.Position));
        else
            Charger(tether)?.CastFromHelper(Actions.Sinblaze, at: at);
    }

    // A cone at each of the three nearest the struck player.
    private void BowShock(int tether)
    {
        if (Target(tether) is not { } target) return;
        var at = new Placement(target.Position, 0f);
        foreach (var other in NearestOthers(target).Take(3).ToList())
            Charger(tether)?.CastFromHelper(Actions.BowShock, at: at.Face(other.Position));
    }
}
