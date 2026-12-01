namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The tuning values for armies and battles (design §9, §16), scenario data like the contest steepness, so batch runs
/// can settle them without code changes.
/// </summary>
public sealed record BattleRules
{
    /// <summary>The values of a scenario that sets none.</summary>
    public static BattleRules Default { get; } = new();

    /// <summary>
    /// The rating points added to a detection contest against an army (design §9): armies are much easier to see than
    /// companies, so with the default of 20 an army within reach is in practice always seen. 0 or more.
    /// </summary>
    public double ArmyDetectionBonus { get; init; } = 20;

    /// <summary>
    /// How much an army weighs the danger of hostile armies its faction believes outnumber it against its goals when it
    /// decides where to march (design §7, <see cref="Decisions.ArmyDecisions"/>). 0 or more; 0 makes armies heed no
    /// danger. With the default of 0.1, an army believed ten times as strong at the place an action leads to costs the
    /// action 0.9, nearly a whole goal of weight 1.
    /// </summary>
    public double ArmyCaution { get; init; } = 0.1;

    /// <summary>
    /// How much leadership raises a side's effective strength in a battle (design §9): the side strikes as hard as its
    /// strength scaled by morale, times 1 plus this times the best leadership among the active characters of the side at
    /// the place, its army leaders among them. 0 or more; with the default of 0.05, a leadership of 10 strikes half as
    /// hard again.
    /// </summary>
    public double LeadershipBonus { get; init; } = 0.05;

    /// <summary>The morale an army loses when its leader is killed, subdued, gives up or switches side. 0 or more.</summary>
    public double LeaderlessMoraleLoss { get; init; } = 20;

    /// <summary>
    /// The danger a character at a battle faces each day, in rating points set against their prowess (design §9). It is
    /// scaled by the enemy's strength advantage, from nothing against no enemy, through the danger itself in an even
    /// battle, to twice it against an enemy with no army of the character's side to face it, as in an overrun. 0 or more.
    /// </summary>
    public double BattleDanger { get; init; } = 2;

    /// <summary>
    /// The share of the enemy's effective strength (strength scaled by morale) that a side loses in troops each round
    /// of a battle, before noise. More than 0.
    /// </summary>
    public double CasualtyRate { get; init; } = 0.1;

    /// <summary>
    /// How much a round's casualties vary: each army's losses are scaled by 1 plus this times a standard normal draw,
    /// and never fall below 0. 0 or more; 0 makes every round exact.
    /// </summary>
    public double Noise { get; init; } = 0.2;

    /// <summary>
    /// The morale an army loses for losing its whole strength in a round: losing a share of its strength costs that
    /// share of this. 0 or more.
    /// </summary>
    public double MoraleLoss { get; init; } = 100;

    /// <summary>
    /// How much each point of a place's fortifications protects its garrison (design §9): the garrison's losses in a
    /// round are divided by 1 plus this times the fortifications. 0 or more; 0 makes fortifications worth nothing.
    /// </summary>
    public double FortificationsFactor { get; init; } = 0.5;

    /// <summary>
    /// The morale below which an army breaks after a round of a battle and retreats, or routs if it has nowhere to go.
    /// From 0 to 100; 0 means no army ever breaks.
    /// </summary>
    public double BreakThreshold { get; init; } = 30;

    /// <summary>
    /// The morale below which a broken army routs even with somewhere to retreat to. From 0 to
    /// <see cref="BreakThreshold"/>.
    /// </summary>
    public double RoutThreshold { get; init; } = 10;
}
