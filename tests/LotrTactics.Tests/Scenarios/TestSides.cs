using LotrTactics.Core.Factions;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// The two sides every test scenario declares unless it says otherwise (<see cref="TestScenario.Sides"/>), as a run
/// gives them: good and evil, each named as its id.
/// </summary>
internal static class TestSides
{
    public static Side Good { get; } = new("good", "good");

    public static Side Evil { get; } = new("evil", "evil");

    /// <summary>The side with the id <paramref name="id"/>: "good", "evil" or "neutral".</summary>
    public static Side Of(string id) =>
        id switch
        {
            "good" => Good,
            "evil" => Evil,
            Side.NeutralId => Side.Neutral,
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Test scenarios declare only good and evil."),
        };
}
