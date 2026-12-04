using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Snapshots;

namespace LotrTactics.Core.Runs;

/// <summary>The run's state as plain data, for a viewer (design §11, ADR-0004).</summary>
public sealed partial class Run
{
    /// <summary>What the run looks like now, as plain data. Taking it changes nothing in the run.</summary>
    public RunSnapshot Snapshot()
    {
        var prospects = new AnchorProspects(Scenario, AnchorRolls, Date);
        return new RunSnapshot(
            Tick,
            Scenario.Calendar.Format(Date),
            EndedBy,
            [.. _companies.Select(c => new CompanySnapshot(c.Id, c.Name, [.. c.Members], SnapshotOf(c.Position, marchPace: 1)))],
            [.. _armies.Select(a => new ArmySnapshot(a.Id, a.Name, a.Faction, a.Strength, a.Morale, a.Leader, SnapshotOf(a.Position, a.MarchPace)))],
            [.. Scenario.Map.Places.Select(p => new PlaceSnapshot(p.Id, _owners.Of(p.Id), Scenario.FortificationsOf(p.Id)))],
            [.. Scenario.Sides.Declared.Select(s => new SideSnapshot(s.Id, s.Name))],
            [.. Hostility.Select(p => (IReadOnlyList<string>)[p.First.Id, p.Second.Id])],
            [.. Scenario.Factions.Select(SnapshotOf)],
            [.. Scenario.Characters.Select(SnapshotOf)],
            [.. Scenario.Anchors.Select(a => SnapshotOf(a, prospects))],
            new FateSnapshot(Fate.Budget, Fate.Free, Fate.Spent, Fate.Refunded, Fate.Locked)
            {
                Lost = Fate.Lost,
                Odds = Scenario.Fate.Price is OddsPrice odds
                    ? new OddsSnapshot(odds.PerPoint, odds.Limit, odds.EarlyDays, odds.EarlyFactor, odds.WithdrawalReturns)
                    : null,
            },
            new IncidentsSnapshot(
                _incidents.Spent,
                [.. _incidents.LastMet.Select(m => new CooldownSnapshot(m.Incident, m.Tick))],
                [.. _incidents.CommonsMet.Select(m => new CommonMetSnapshot(m.Incident, m.Subject))],
                [.. _delays.OrderBy(d => d.Key, StringComparer.Ordinal).Select(d => new DelaySnapshot(d.Key, d.Value))]))
        {
            Verdict = Verdict is { } verdict ? new VerdictSnapshot(verdict.Id, verdict.Side.Id, verdict.Tick) : null,
            DaysPlayedOn = DaysPlayedOn,
        };
    }

    /// <param name="marchPace">How many days the company or army takes for each travel day of a route: 1 for a company.</param>
    private PositionSnapshot SnapshotOf(Position position, decimal marchPace) =>
        position switch
        {
            AtPlace at => new AtPlaceSnapshot(at.Place),
            OnRoute on => new OnRouteSnapshot(on.Route, on.From, on.To, on.DaysTravelled, Scenario.Map.Route(on.Route).TravelDays * marchPace),
            _ => throw new NotSupportedException($"A {position.GetType().Name} has no snapshot yet."),
        };

    /// <summary>The anchor as the anchor panel shows it: once it has rolled, with the probability it rolled at.</summary>
    private AnchorSnapshot SnapshotOf(Anchor anchor, AnchorProspects prospects)
    {
        var roll = _anchors.Rolls.FirstOrDefault(r => string.Equals(r.Anchor, anchor.Id, StringComparison.Ordinal));
        var prospect = roll is null ? prospects.Of(anchor) : (AnchorProspect?)null;
        return new AnchorSnapshot(
            anchor.Id,
            anchor.Name,
            roll?.Tick,
            roll?.Fired ?? false,
            roll?.Probability ?? Fate.ProbabilityOf(anchor, Tick),
            [.. Fate.PlacementsOn(anchor.Id).Select(p =>
                new PlacementSnapshot(p.Placement.Shift, p.Placement.Tick, p.Cost, p.State, p.SettledOn) { Lost = p.Lost })])
        {
            Hinge = anchor.Hinge,
            Source = anchor.Source,
            Arc = anchor.Arc,
            Follows = anchor.Follows,
            EarlyProbability = roll is null ? Fate.EarlyProbabilityOf(anchor) : null,
            Withdrawal = Fate.WithdrawalFrom(anchor.Id, Tick) is { } withdrawal ? new WithdrawalSnapshot(withdrawal.Returns, withdrawal.Loses) : null,
            Opens = prospect is { OpensIn: > 0 } ? Tick + prospect.Value.OpensIn : null,
            Passed = prospect is { Passed: true },
        };
    }

    /// <summary>The faction, with its dispositions toward every declared side, in declaration order, 0 included.</summary>
    private FactionSnapshot SnapshotOf(Faction faction)
    {
        var dispositions = DispositionsOf(faction.Id);
        return new FactionSnapshot(
            faction.Id,
            faction.Name,
            SideOfFaction(faction.Id).Id,
            [.. Scenario.Sides.Declared.Select(side => new DispositionSnapshot(side.Id, dispositions.Toward(side)))],
            _leaders.Of(faction.Id));
    }

    private CharacterSnapshot SnapshotOf(Character character)
    {
        var pool = _pools.Of(character.Id);
        return new CharacterSnapshot(
            character.Id,
            character.Name,
            _states.FactionOf(character.Id),
            _states.SideOf(character.Id).Id,
            _states.Of(character.Id),
            _states.DominatorOf(character.Id),
            pool.Will,
            pool.Hope,
            new RatingsSnapshot(
                character.Ratings.Prowess,
                character.Ratings.Stealth,
                character.Ratings.Perception,
                character.Ratings.Leadership,
                character.Ratings.Persuasion),
            [.. _items.HeldBy(character.Id).Select(item => Scenario.Item(item).Name)]);
    }
}
