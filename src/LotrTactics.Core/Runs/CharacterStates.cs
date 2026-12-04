using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The state of every character in a run (design §5), and <see cref="Change"/>, the one way any of them changes. Every
/// character starts active, but those who start dominated (<see cref="DominatorOf"/>). Whatever changes a state (an
/// encounter, an escape, an anchor, a drained pool, later the lure of an item) goes through <see cref="Change"/>, so the
/// rules of the states table, where the character goes and the record of changes are kept in one place. It also says
/// which side each character is on now, and which faction they serve.
/// </summary>
internal sealed partial class CharacterStates
{
    private readonly Scenario _scenario;
    private readonly FactionDispositions _sides;
    private readonly WorkCounter _work;
    private readonly Dictionary<string, string?> _factions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Standing> _standings = new(StringComparer.Ordinal);
    private readonly List<StateChange> _changes = [];

    /// <summary>The subdued, by their indexes in the scenario's order of characters.</summary>
    private readonly SortedSet<int> _subdued = [];

    /// <summary>
    /// By company id, what its members who act are together, as worked out for a list of members. Once one of those members
    /// changes, it is taken out, and once a faction changes side, it is worked out again but for the ratings.
    /// </summary>
    private readonly Dictionary<string, ActingCompany> _acting = new(StringComparer.Ordinal);

    /// <param name="sides">Each faction's side as it is now, which its members are on unless they have switched side.</param>
    /// <param name="work">Counts the work of finding out about characters.</param>
    public CharacterStates(Scenario scenario, FactionDispositions sides, WorkCounter work)
    {
        _scenario = scenario;
        _sides = sides;
        _work = work;
        foreach (var character in scenario.Characters)
        {
            _factions.Add(character.Id, scenario.FactionOf(character.Id));
            _standings.Add(character.Id, new Standing(CharacterState.Active, Permanent: false, Since: 0, SwitchedTo: null, KeptSide: false, By: null));
        }

        StartDominated();
    }

    /// <summary>Every change of state so far, in the order they happened.</summary>
    public IReadOnlyList<StateChange> Changes => _changes;

    /// <summary>
    /// How often anything has changed that the state, side or faction of a character follows from: their states, and the sides
    /// of the factions. While it stays the same, so does what was worked out from them.
    /// </summary>
    public int Version => _changes.Count + _sides.Changes.Count;

    /// <summary>The subdued, held captive or dominated, in the scenario's order of characters, as they are now.</summary>
    public IReadOnlyList<string> Subdued => _subdued.Count == 0 ? [] : [.. _subdued.Select(i => _scenario.Characters[i].Id)];

    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public CharacterState Of(string character) => StandingOf(character).State;

    /// <summary>
    /// Whether <paramref name="character"/> is in their state for good, never to change again: killed, or given up by
    /// leaving for good (<see cref="StateRules.CanBePermanent"/>).
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public bool IsPermanent(string character) => StandingOf(character).Permanent;

    /// <summary>The tick <paramref name="character"/> entered their state on: 0 for a character who has always been active.</summary>
    public int Since(string character) => StandingOf(character).Since;

    /// <summary>
    /// Whether <paramref name="character"/> acts (<see cref="StateRules.Acts"/>): active characters do, and corrupted
    /// ones, for the side they switched to.
    /// </summary>
    public bool Acts(string character) => StateRules.Acts(Of(character));

    /// <summary>
    /// The side <paramref name="character"/> is on now: their faction's side as it is now, or for a factionless
    /// character, the one their own disposition gives; or, once they are corrupted, the side they switched to, recorded
    /// when they were corrupted as the side what corrupted them names (design §5). A corrupted character stays
    /// on that side if they are then subdued, give up or are killed, whatever their faction does later, and only an
    /// active character is back on their faction's side, as it is then.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public Side SideOf(string character) => StandingOf(character).SwitchedTo ?? OwnSideOf(character);

    /// <summary>
    /// The side <paramref name="army"/> fights for now: its faction's (<see cref="FactionDispositions.SideOf(Army)"/>), so
    /// that whether a character acts for an army's side can be read here.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with the army's faction's id.</exception>
    public Side SideOf(Army army) => _sides.SideOf(army);

    /// <summary>Whether <paramref name="side"/> and <paramref name="other"/> are hostile to each other now (<see cref="FactionDispositions.AreHostile"/>).</summary>
    public bool AreHostile(Side side, Side other) => _sides.AreHostile(side, other);

    /// <summary>Whether any of <paramref name="sides"/> and any of <paramref name="others"/> are hostile to each other now.</summary>
    public bool AreAnyHostile(IReadOnlyList<Side> sides, IReadOnlyList<Side> others) => _sides.AreAnyHostile(sides, others);

    /// <summary>
    /// The factions <paramref name="company"/>'s members who act are in now (<see cref="FactionOf"/>), in the scenario's
    /// faction order.
    /// </summary>
    public IReadOnlyList<string> FactionsOf(Company company) => ActingIn(company).Factions;

    /// <summary>
    /// What <paramref name="company"/>'s members who act are together now. It is worked out again only once something it
    /// follows from has changed.
    /// </summary>
    public ActingCompany ActingIn(Company company)
    {
        int sidesAsOf = _sides.Changes.Count;
        if (!_acting.TryGetValue(company.Id, out var known) || !ReferenceEquals(known.Members, company.Members) || known.SidesAsOf != sidesAsOf)
        {
            var before = known is not null && ReferenceEquals(known.Members, company.Members) ? known : null;
            _acting[company.Id] = known = new ActingCompany(company.Members, FactionsActingAmong(company.Members), this, sidesAsOf, before);
        }

        return known;
    }

    private List<string> FactionsActingAmong(IReadOnlyList<string> members)
    {
        _work.WorkedOutFactions();
        List<string> factions = [];
        for (int i = 0; i < members.Count; i++)
        {
            if (Acts(members[i]) && FactionOf(members[i]) is { } faction)
            {
                factions.Add(faction);
            }
        }

        return _scenario.InFactionOrder(factions);
    }

    /// <summary>The ratings a company with <paramref name="members"/> has as one now.</summary>
    public CompanyRatings RatingsOf(IReadOnlyList<string> members)
    {
        _work.WorkedOutRatings();
        var acting = new CompanyRatings(Perception: 0, Prowess: 0, Leadership: 0, Stealth: int.MaxValue);
        int weakest = int.MaxValue;
        for (int i = 0; i < members.Count; i++)
        {
            var ratings = _scenario.Character(members[i]).Ratings;
            weakest = Math.Min(weakest, ratings.Stealth);
            if (Acts(members[i]))
            {
                acting = new CompanyRatings(
                    Math.Max(acting.Perception, ratings.Perception),
                    Math.Max(acting.Prowess, ratings.Prowess),
                    Math.Max(acting.Leadership, ratings.Leadership),
                    Math.Min(acting.Stealth, ratings.Stealth));
            }
        }

        return acting.Stealth == int.MaxValue ? acting with { Stealth = weakest } : acting;
    }

    /// <summary>The best perception among the members of <paramref name="company"/> that <paramref name="counts"/> holds for.</summary>
    /// <exception cref="InvalidOperationException">It holds for no member of the company.</exception>
    public int BestPerception(Company company, Func<string, bool> counts)
    {
        _work.WorkedOutRatings();
        return ActingMembers.Of(company, _scenario, counts).Max(c => c.Ratings.Perception);
    }

    /// <summary>
    /// The faction <paramref name="character"/> is in now, which they search for, tell what they see and decide by: the
    /// one they start in, or once they have switched side, the first faction in the scenario's order that is on the side
    /// they switched to now, since a corrupted character serves that side (design §5). One corrupted to the side they were
    /// on already serves their own faction still, while it is on that side. A character who switches to a side no faction
    /// is on, or who starts in no faction, is in none.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public string? FactionOf(string character)
    {
        string? faction = OwnFactionOf(character);
        var standing = StandingOf(character);
        if (standing.SwitchedTo is not { } side || faction is null || (standing.KeptSide && _sides.SideOf(faction) == side))
        {
            return faction;
        }

        return FirstFactionOn(side);
    }

    private string? FirstFactionOn(Side side) => _scenario.Factions.FirstOrDefault(f => _sides.SideOf(f.Id) == side)?.Id;

    /// <summary>
    /// The id of the company or army that subdued <paramref name="character"/> (<see cref="StateChange.By"/>), or null if
    /// they are not subdued or no one did.
    /// </summary>
    public string? HeldBy(string character) => StandingOf(character) is { State: CharacterState.Subdued } standing ? standing.By : null;

    /// <summary>
    /// The state a subdued <paramref name="character"/> goes back to when they get free: corrupted if they were
    /// corrupted when they were taken, otherwise active.
    /// </summary>
    public CharacterState Freed(string character) => StandingOf(character).SwitchedTo is not null ? CharacterState.Corrupted : CharacterState.Active;

    /// <summary>
    /// Changes <paramref name="character"/> to <paramref name="to"/> on <paramref name="tick"/>, if the states table allows
    /// it (<see cref="StateRules.CanChange"/>), and moves them to where that state puts them:
    /// <list type="bullet">
    /// <item>Subdued: out of their company and into <paramref name="by"/>'s, which holds them. With no
    /// <paramref name="by"/>, or if that company is gone (its own characters overcome in the same encounter), into a
    /// company of one where they stand, held by no one, or by the army <paramref name="by"/> names, if it is one.</item>
    /// <item>Killed: out of every company.</item>
    /// <item>Free again after being subdued (<see cref="Freed"/>): out of the company that held them into a company of one
    /// where it stands. A dominated character made active goes free where they stand, in the company they are in.</item>
    /// <item>Corrupted otherwise: they have switched side, so they leave their companions and travel on alone from where
    /// they stand, as a company of one named after them, unless they are alone already.</item>
    /// <item>Any other change leaves them where they are.</item>
    /// </list>
    /// </summary>
    /// <param name="companies">The run's companies, which the change updates.</param>
    /// <param name="by">The id of the company or army on the other side of the change (<see cref="StateChange.By"/>), or null.</param>
    /// <param name="permanent">Whether the change can never be undone. Being killed always is.</param>
    /// <param name="corruptedTo">
    /// For a change to corrupted, the side named by what corrupted them (spec "Corruption to a named side"), which they
    /// switch to; a character already on it is corrupted but stays on it. Unused for a character who switched side
    /// before, who keeps the side they switched to then, as one freed after being taken while corrupted does.
    /// </param>
    /// <returns>The change, or null if it cannot happen, such as for a character who is already killed.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="permanent"/> is set for a state that cannot be entered for good, or a character who has not switched
    /// side is corrupted with no <paramref name="corruptedTo"/>.
    /// </exception>
    public StateChange? Change(
        string character, CharacterState to, int tick, CompanyList companies, string? by = null, bool permanent = false, Side? corruptedTo = null)
    {
        var from = StandingOf(character);
        if (!StateRules.CanChange(from.State, from.Permanent, to))
        {
            return null;
        }

        if (permanent && !StateRules.CanBePermanent(to))
        {
            throw new ArgumentException($"A character cannot become {to} permanently.", nameof(permanent));
        }

        var switchedTo = to == CharacterState.Active ? null
            : from.SwitchedTo ?? (to != CharacterState.Corrupted ? null
            : corruptedTo ?? throw new ArgumentException($"Nothing names the side '{character}' is corrupted to.", nameof(corruptedTo)));

        bool keptSide = switchedTo is not null && (from.SwitchedTo is null ? switchedTo == OwnSideOf(character) : from.KeptSide);

        string name = _scenario.Character(character).Name;
        bool dominated = EndDomination(character);
        switch (to)
        {
            case CharacterState.Subdued when by is not null && companies.WithId(by) is not null:
                CompanyChanges.JoinCompanyWithId(companies, character, by);
                break;
            case CharacterState.Subdued:
                CompanyChanges.SetApart(companies, character, name);
                break;
            case CharacterState.Killed:
                CompanyChanges.Drop(companies, character);
                break;
            case CharacterState.Active when dominated:
                break;
            case CharacterState.Active or CharacterState.Corrupted when from.State == CharacterState.Subdued:
                CompanyChanges.SetApart(companies, character, name);
                break;
            case CharacterState.Corrupted:
                CompanyChanges.Leave(companies, character, name);
                break;
        }

        var change = new StateChange(tick, character, from.State, to, by, permanent || StateRules.IsAlwaysPermanent(to));
        _standings[character] = new Standing(to, change.Permanent, tick, switchedTo, keptSide, by);
        foreach (var (company, acting) in _acting)
        {
            _work.LookedAtOne();
            if (acting.Members.Contains(character))
            {
                _acting.Remove(company);
            }
        }

        NoteSubdued(character, to);
        _changes.Add(change);
        return change;
    }

    private void NoteSubdued(string character, CharacterState state)
    {
        int index = _scenario.IndexOfCharacter(character);
        if (state == CharacterState.Subdued)
        {
            _subdued.Add(index);
        }
        else
        {
            _subdued.Remove(index);
        }
    }

    private Standing StandingOf(string character) =>
        _standings.TryGetValue(character, out var standing)
            ? standing
            : throw new KeyNotFoundException($"The scenario has no character '{character}'.");

    /// <summary>The id of the faction <paramref name="character"/> is a member of, or null if they are factionless.</summary>
    private string? OwnFactionOf(string character) =>
        _factions.TryGetValue(character, out string? faction)
            ? faction
            : throw new KeyNotFoundException($"The scenario has no character '{character}'.");

    /// <summary>
    /// The side <paramref name="character"/> is on unless they have switched side: their faction's as it is now, or for a
    /// factionless character, the one their own disposition gives.
    /// </summary>
    private Side OwnSideOf(string character) =>
        OwnFactionOf(character) is { } faction ? _sides.SideOf(faction) : _scenario.SideOf(character);

    /// <param name="SwitchedTo">
    /// The side the character switched to when they were corrupted, which they are on until they are active again, or null
    /// if they have not switched side.
    /// </param>
    /// <param name="KeptSide">Whether <paramref name="SwitchedTo"/> is the side they were on already when they were corrupted.</param>
    /// <param name="By">The id of the company or army that put them in their state, or null.</param>
    private sealed record Standing(CharacterState State, bool Permanent, int Since, Side? SwitchedTo, bool KeptSide, string? By);
}
