using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="To"/> took over the leadership of <paramref name="Faction"/> from
/// <paramref name="From"/>, who had been killed or had left for good (design §5). Plain data, so a run's successions
/// can be written out (ADR-0004).
/// </summary>
/// <param name="From">The id of the leader who was succeeded.</param>
/// <param name="To">The id of the new leader: the next character in the faction's line who is alive and hasn't left for good.</param>
public sealed record Succession(int Tick, string Faction, string From, string To);

/// <summary>
/// Who leads each faction in a run (design §5): at first, the leaders the scenario gives (<see cref="Factions.Faction.Leader"/>).
/// A faction the scenario gives no leader has none. <see cref="Settle"/> is the one way a leader changes.
/// </summary>
internal sealed class FactionLeaders
{
    private readonly Scenario _scenario;
    private readonly Dictionary<string, string?> _leaders = new(StringComparer.Ordinal);
    private (Position? Position, LeaderWhereabouts? At)[] _whereabouts = [];
    private LeaderWhereabouts?[] _whereTheyAre = [];
    private int _settledAsOf;

    public FactionLeaders(Scenario scenario)
    {
        _scenario = scenario;
        foreach (var faction in scenario.Factions)
        {
            _leaders.Add(faction.Id, faction.Leader);
        }
    }

    /// <summary>How often a faction's leader has changed so far, to another or to none.</summary>
    public int Changes { get; private set; }

    /// <summary>The id of the character who leads <paramref name="faction"/> now, or null if no one does.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public string? Of(string faction) =>
        _leaders.TryGetValue(faction, out string? leader)
            ? leader
            : throw new KeyNotFoundException($"The scenario has no faction '{faction}'.");

    /// <summary>
    /// Where the leader of each faction is now, in the scenario's order of factions: at the place their company is at, or
    /// making for the place at the end of the route it is on. Null for a faction with no leader, or one in no company, killed
    /// this tick. What it gives stays as it is, whoever moves later: it is made anew only once a leader has gone elsewhere.
    /// </summary>
    public IReadOnlyList<LeaderWhereabouts?> WhereTheyAre(CompanyList companies)
    {
        var factions = _scenario.Factions;
        bool changed = _whereabouts.Length != factions.Count;
        if (changed)
        {
            _whereabouts = new (Position?, LeaderWhereabouts?)[factions.Count];
        }

        for (int i = 0; i < _whereabouts.Length; i++)
        {
            var (leader, last) = (Of(factions[i].Id), _whereabouts[i]);
            var position = leader is null ? null : companies.CompanyOf(leader)?.Position;
            if (!ReferenceEquals(position, last.Position) || !string.Equals(position is null ? null : leader, last.At?.Leader, StringComparison.Ordinal))
            {
                _whereabouts[i] = (position, position is null ? null : new LeaderWhereabouts(leader!, PlaceOf(position)));
                changed = true;
            }
        }

        return changed ? _whereTheyAre = Array.ConvertAll(_whereabouts, w => w.At) : _whereTheyAre;
    }

    private static string PlaceOf(Position position) =>
        position switch
        {
            AtPlace at => at.Place,
            OnRoute on => on.To,
            _ => throw new NotSupportedException($"A company at a {position.GetType().Name} has no place to make for."),
        };

    /// <summary>
    /// The side <paramref name="faction"/>'s leader pulls its disposition toward (design §5):
    /// <list type="bullet">
    /// <item>while they are active, the side the faction started on, so that a faction swayed off it comes back once its
    /// leader is free; or, for a faction that started neutral, the side it is on now, so that a leader holds a faction
    /// that was won on the side it joined, and pulls a faction that was never won nowhere;</item>
    /// <item>once they are corrupted, the side they switched to (<see cref="CharacterStates.SideOf(string)"/>);</item>
    /// <item>while they are dominated, their dominator's side (<see cref="CharacterStates.DominatorOf"/>).</item>
    /// </list>
    /// It is neutral, a pull toward nowhere, for a leader who is otherwise subdued, such as captured, or has given up, and
    /// for a faction with no leader.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    /// <param name="sides">The side each faction started on.</param>
    public Side PullsToward(string faction, CharacterStates states, FactionDispositions sides) =>
        Of(faction) is not { } leader ? Side.Neutral
        : states.DominatorOf(leader) is { } dominator ? states.SideOf(dominator)
        : states.Of(leader) == CharacterState.Active ? ActiveLeaderPullsToward(faction, leader, states, sides)
        : states.Acts(leader) ? states.SideOf(leader)
        : Side.Neutral;

    /// <summary>
    /// The side the active <paramref name="leader"/> of <paramref name="faction"/> pulls it toward: the side it started
    /// on, or if it started neutral, the side it is on now, which is their own (<see cref="CharacterStates.SideOf(string)"/>).
    /// </summary>
    private static Side ActiveLeaderPullsToward(string faction, string leader, CharacterStates states, FactionDispositions sides) =>
        sides.StartingSideOf(faction) is { IsNeutral: false } started ? started : states.SideOf(leader);

    /// <summary>
    /// Hands the leadership of every faction, in the scenario's order, whose leader has been killed or has left
    /// for good (<see cref="CharacterStates.IsPermanent"/>) to the next character in its line of succession who is
    /// neither, skipping those who are. A faction with no one left in its line has no leader from then on. A leader in
    /// any other state, such as captured or corrupted, stays the leader. Unless a state has changed since the last time, there
    /// is no one to look at, since no one starts a run killed or gone for good.
    /// </summary>
    /// <returns>The successions, in the scenario's faction order. A line running out is none.</returns>
    /// <param name="work">Counts the leaders looked at.</param>
    public List<Succession> Settle(CharacterStates states, int tick, WorkCounter work)
    {
        var successions = new List<Succession>();
        if (_settledAsOf == states.Changes.Count)
        {
            return successions;
        }

        _settledAsOf = states.Changes.Count;
        foreach (var faction in _scenario.Factions)
        {
            if (_leaders[faction.Id] is not { } leader)
            {
                continue;
            }

            work.CheckedCharacter();
            if (!states.IsPermanent(leader))
            {
                continue;
            }

            string? successor = faction.LineOfSuccession
                .Prepend(faction.Leader!)
                .SkipWhile(s => !string.Equals(s, leader, StringComparison.Ordinal))
                .Skip(1)
                .FirstOrDefault(s => !states.IsPermanent(s));
            _leaders[faction.Id] = successor;
            Changes++;
            if (successor is not null)
            {
                successions.Add(new Succession(tick, faction.Id, leader, successor));
            }
        }

        return successions;
    }
}
