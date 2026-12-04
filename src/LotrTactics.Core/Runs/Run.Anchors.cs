using LotrTactics.Core.Anchors;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>What the anchors that fire bring about in a run (design §4).</summary>
public sealed partial class Run
{
    private readonly CharacterGoals _goals;

    /// <summary>The goals <paramref name="character"/> strives for now: the scenario's, unless an anchor has rewritten them.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public IReadOnlyList<Goal> GoalsOf(string character) => _goals.Of(character);

    /// <summary>Every anchor effect skipped so far because it could no longer apply, in the order it happened.</summary>
    public IReadOnlyList<SkippedEffect> SkippedEffects => _anchors.Skipped;

    /// <summary>
    /// Writes an anchor firing, then what came of its effects in order: changes of state, each followed by the items taken
    /// from that character, items changing hands, armies appearing and leaving the run, and effects skipped. All are
    /// known to those who know the anchor fired, who believe an item's new holder has it. An item destroyed or an army
    /// adjusted has no entry but the anchor's own. Each character and army an item's destruction brings down has one
    /// (<see cref="Write(BoundKilled, List{string})"/>, <see cref="Write(BoundMoraleLost, List{string})"/>), and so has an
    /// item back with its maker, after the effects (<see cref="Write(ItemReturned)"/>). A dominated character going free is known, as every freeing is, to
    /// their faction and their dominator's (<see cref="Write(Freeing)"/>). Then come the wills that failed, the claims made and
    /// the characters who gave up once the effects had applied, known, as every will failing is, to the factions of those
    /// travelling with the character.
    /// </summary>
    private void Write(AnchorFiring firing)
    {
        var knownTo = KnowersOf(firing.Anchor);
        Write(firing.Anchor.Template, knownTo);
        foreach (var outcome in firing.Outcomes)
        {
            switch (outcome)
            {
                case StateChanged changed:
                    Write(changed.Change, changed.ByName, knownTo);
                    foreach (var transfer in changed.Taken)
                    {
                        Write(transfer, knownTo);
                    }

                    break;
                case ItemPassed passed:
                    Write(passed.Transfer, knownTo);
                    break;
                case BoundKilled killed:
                    Write(killed, knownTo);
                    break;
                case BoundMoraleLost lost:
                    Write(lost, knownTo);
                    break;
                case ItemReturned returned:
                    Write(returned);
                    break;
                case PoolFailed failed:
                    Write(failed.Failure);
                    break;
                case ArmyAdded added:
                    _fielded.Add(added.Army);
                    Write(
                        Scenario.Templates.ArmyAppears!,
                        knownTo,
                        (ChronicleSlots.Army, added.Army.Name),
                        (ChronicleSlots.Place, Scenario.Map.Place(((AtPlace)added.Army.Position).Place).Name));
                    break;
                case ArmyRemoved removed:
                    NoteRemoved(removed.Army);
                    Write(Scenario.Templates.ArmyRemoved!, knownTo, (ChronicleSlots.Army, removed.Army.Name));
                    break;
                case SideChanged changed:
                    Write(changed.Change);
                    break;
                case HostilityChanged changed:
                    Write(changed.Change);
                    break;
                case DominationEnded ended:
                    Write(ended.Freeing);
                    break;
                case Skipped skipped:
                    Write(
                        Scenario.Templates.EffectSkipped!,
                        knownTo,
                        (ChronicleSlots.Anchor, firing.Anchor.Name),
                        (ChronicleSlots.Subject, skipped.SubjectName));
                    break;
                default:
                    throw new NotSupportedException($"A {outcome.GetType().Name} has no chronicle entry yet.");
            }
        }
    }
}
