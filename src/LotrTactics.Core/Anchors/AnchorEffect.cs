using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Anchors;

/// <summary>
/// A change an anchor makes to a run when it fires, from the fixed set of design §4. An effect that can no longer apply
/// when its anchor fires, such as one on a character who has been killed, is skipped and noted
/// (<see cref="SkippedEffect"/>).
/// </summary>
public abstract record AnchorEffect
{
    /// <summary>
    /// The ids of the characters the effect acts on or through, in the order it names them: their factions come to know
    /// the anchor fired. The characters a planted belief is about are not among them, since they are not told of it.
    /// </summary>
    public abstract IReadOnlyList<string> Involved { get; }
}

/// <summary>
/// When its anchor fired on <paramref name="Tick"/>, the effect <paramref name="Effect"/> of the anchor
/// <paramref name="Anchor"/> could no longer apply to <paramref name="Subject"/>, so it was skipped. Plain data
/// (ADR-0004).
/// </summary>
/// <param name="Subject">
/// The id of the character, item, army or faction the effect could not apply to, or for a change of hostility that already
/// held, the two sides' ids joined by a comma, in the order the effect names them.
/// </param>
public sealed record SkippedEffect(int Tick, string Anchor, AnchorEffect Effect, string Subject);

/// <summary>
/// <paramref name="Character"/> is put at <paramref name="Place"/>, even from the middle of a route. A character who
/// travels with others leaves their company first, as with <see cref="LeaveCompany"/>.
/// </summary>
public sealed record MoveCharacter(string Character, string Place) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [Character];
}

/// <summary>
/// <paramref name="Character"/> joins the company <paramref name="CompanyOf"/> is in, wherever it is, and leaves their
/// own. A company that loses its last member is gone.
/// </summary>
public sealed record JoinCompany(string Character, string CompanyOf) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [Character, CompanyOf];
}

/// <summary>
/// <paramref name="Character"/> leaves their company and travels on alone from where it stands, as a company of one
/// named after them. A character who is already alone stays as they are.
/// </summary>
public sealed record LeaveCompany(string Character) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [Character];
}

/// <summary>
/// <paramref name="Character"/> changes to <paramref name="To"/> (design §5), as the states table allows: a change to
/// the state they are already in, or out of being killed, is skipped. Subdued, they are held by the company of
/// <paramref name="ByCompanyOf"/>, which also takes what they carry; killed, that company killed them and takes it.
/// Freed from being subdued, they get away from the company that held them; made active while dominated, they go free of
/// their dominator's hold where they stand.
/// </summary>
/// <param name="ByCompanyOf">
/// The id of the character whose company is on the other side of a change to subdued or killed, or null for any other
/// change. If that character no longer acts, the change is skipped.
/// </param>
/// <param name="Permanent">Whether the change can never be undone: only giving up (by leaving) or being killed can be.</param>
/// <param name="Side">
/// For a change to corrupted, the side they switch to (spec "Corruption to a named side"), unless they switched side
/// before; null for any other change.
/// </param>
public sealed record ChangeState(string Character, CharacterState To, string? ByCompanyOf = null, bool Permanent = false, Side? Side = null) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => ByCompanyOf is { } by ? [Character, by] : [Character];
}

/// <summary>
/// <paramref name="Item"/> passes to <paramref name="To"/>: handed over by its holder, who refuses if they have claimed it
/// (design §5), or taken from them <paramref name="ByForce"/>, which a claim does not stop. Skipped if the holder refuses,
/// the item has been destroyed, <paramref name="From"/> is given and no longer holds it, or <paramref name="To"/> is
/// killed or holds it already.
/// </summary>
/// <param name="From">The id of the character who must hold the item for it to pass, or null if anyone may.</param>
public sealed record TransferItem(string Item, string To, string? From = null, bool ByForce = false) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => From is { } from ? [To, from] : [To];
}

/// <summary>
/// <paramref name="Item"/> is destroyed: from then on no one holds it and its effects stop, and the characters and
/// factions bound to it (<see cref="Items.Bound"/>) are brought down with it. Its holder refuses if they
/// have claimed it (design §5), unless it is destroyed <paramref name="ByForce"/>. Skipped if the holder refuses, the item
/// has been destroyed already, its destruction is restricted to another place than where it is
/// (<see cref="Items.RestrictedDestruction"/>), or <paramref name="Holder"/> is given and no longer holds it.
/// </summary>
/// <param name="Holder">The id of the character who must hold the item for it to be destroyed, or null if anyone may.</param>
public sealed record DestroyItem(string Item, string? Holder = null, bool ByForce = false) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => Holder is { } holder ? [holder] : [];
}

/// <summary>
/// <paramref name="Character"/>'s <paramref name="Pool"/> moves by <paramref name="By"/>, staying from 0 to 100 (design
/// §5). A will this spends fails on the same day, and one whose hope it spends gives up. Skipped for a character who is
/// killed.
/// </summary>
/// <param name="CorruptsTo">
/// For an effect that lowers a will, the side named as what lowered it: a will this spends fails to that side, unless the
/// character holds an item that can corrupt (spec "Corruption to a named side"). Null for any other effect.
/// </param>
public sealed record AdjustPool(string Character, Pool Pool, double By, Side? CorruptsTo = null) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [Character];
}

/// <summary>
/// <paramref name="Character"/>'s goals become <paramref name="Goals"/> (design §7), in place of all they had: from the
/// next day, their company decides by them. Skipped for a character who is killed.
/// </summary>
public sealed record RewriteGoals(string Character, IReadOnlyList<Goal> Goals) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [Character];
}

/// <summary>
/// <paramref name="Faction"/> comes to believe that each of <paramref name="Characters"/> is at <paramref name="Place"/>
/// (design §6), true or false, as of the day the anchor fires. With no place, it believes where each of them truly is,
/// which is skipped for a character who is killed.
/// </summary>
public sealed record PlantPositionBelief(string Faction, IReadOnlyList<string> Characters, string? Place = null) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [];
}

/// <summary>
/// <paramref name="Faction"/> comes to believe that <paramref name="Holder"/> holds <paramref name="Item"/> (design §6),
/// true or false, as of the day the anchor fires. With no holder, it believes who truly holds it, which is skipped for an
/// item that has been destroyed.
/// </summary>
public sealed record PlantHolderBelief(string Faction, string Item, string? Holder = null) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [];
}

/// <summary>
/// <paramref name="Faction"/>'s dispositions move by <paramref name="By"/> toward <paramref name="Side"/>, or away from
/// it for less than 0: up toward it and down toward every side hostile to it, or the reverse, each staying from -100 to
/// +100, and its side follows (design §5). Skipped for a fixed faction, whose dispositions never move. The faction comes
/// to know the anchor fired.
/// </summary>
public sealed record ShiftDisposition(string Faction, Side Side, int By) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [];
}

/// <summary>
/// <paramref name="First"/> and <paramref name="Second"/>, two different declared sides, become hostile to each other if
/// <paramref name="Hostile"/>, or make peace if not (spec "Sides and hostility"), from the moment the anchor fires: an
/// anchor later in the same roll, and everything else that reads hostility, sees it at once. Skipped if it already holds.
/// The change is known to every faction, as hostility is open to see.
/// </summary>
public sealed record SetHostility(Side First, Side Second, bool Hostile) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [];
}

/// <summary>
/// <paramref name="Army"/> joins the run where it stands, at a place, as a scenario's army does when a run starts (design
/// §5): from the next day it marches by its goals. It comes after the armies already in the run. Its leader, if they
/// can lead it then, comes to its place with their company; otherwise it comes without a leader.
/// </summary>
public sealed record AddArmy(Army Army) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => Army.Leader is { } leader ? [leader] : [];
}

/// <summary>
/// An effect on <paramref name="Army"/>, the id of an army the scenario or an anchor fields. Skipped if the army is not in
/// the run when the anchor fires: not added yet, or gone already. The army's faction comes to know the anchor fired.
/// </summary>
public abstract record ArmyEffect(string Army) : AnchorEffect
{
    public override IReadOnlyList<string> Involved => [];
}

/// <summary>
/// The army <paramref name="Army"/> leaves the run, wherever it is, as an army lost to the war. Skipped if it is not in
/// the run: not added yet, or gone already.
/// </summary>
public sealed record RemoveArmy(string Army) : ArmyEffect(Army);

/// <summary>
/// The army <paramref name="Army"/>'s strength moves by <paramref name="StrengthBy"/> troops, staying 0 or more, and its
/// morale by <paramref name="MoraleBy"/>, staying from <see cref="Armies.Army.LowestMorale"/> to
/// <see cref="Armies.Army.HighestMorale"/> (design §5), as an event heartens or shakes an army. Skipped if it is not in the
/// run: not added yet, or gone already.
/// </summary>
public sealed record AdjustArmy(string Army, int StrengthBy, double MoraleBy) : ArmyEffect(Army);

/// <summary>
/// The army <paramref name="Army"/>'s goals become <paramref name="Goals"/> (design §7), in place of all it had, as an
/// order sends an army out or calls it home: it marches by them from its next march on, wherever it stands, which is that
/// same day for an anchor that fires while companies travel, since armies march after them. Skipped if it is not in the
/// run: not added yet, or gone already.
/// </summary>
public sealed record RewriteArmyGoals(string Army, IReadOnlyList<Goal> Goals) : ArmyEffect(Army);
