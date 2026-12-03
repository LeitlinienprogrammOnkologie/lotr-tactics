using System.Globalization;
using System.Text.RegularExpressions;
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

    /// <summary>
    /// <paramref name="json"/> with each disposition of one number, which only two sides hostile to each other allow,
    /// written as the same dispositions toward good and toward evil.
    /// </summary>
    public static string WithDispositionsTowardEach(string json) =>
        Regex.Replace(
            json,
            @"""disposition"": (-?\d+)",
            m => $$"""
                "dispositions": { "good": {{m.Groups[1].Value}}, "evil": {{-int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)}} }
                """);

    /// <summary><paramref name="json"/>, a scenario on good and evil, with the two not hostile to each other.</summary>
    public static string AtPeace(string json) =>
        WithDispositionsTowardEach(TestScenario.Replace(json, """ "hostility": [ ["good", "evil"] ],""", """ "hostility": [],"""));
}
