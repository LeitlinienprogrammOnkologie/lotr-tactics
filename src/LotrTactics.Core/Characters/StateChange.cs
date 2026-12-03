namespace LotrTactics.Core.Characters;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Character"/> went from <paramref name="From"/> to <paramref name="To"/>
/// (design §5). Plain data, so a run's changes of state can be written out (ADR-0004).
/// </summary>
/// <param name="By">
/// The id of the company on the other side of the change, or null if there was none: the company that subdued the
/// character and now holds them, the one that killed them, or the one they escaped from. A character taken in battle by
/// an army with no leader is held by the army itself, and this is the army's id.
/// </param>
/// <param name="Permanent">Whether the change can never be undone: always for being killed (<see cref="StateRules"/>).</param>
public sealed record StateChange(int Tick, string Character, CharacterState From, CharacterState To, string? By = null, bool Permanent = false);
