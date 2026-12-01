using System.Reflection;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// What a viewer reads from a run is plain data (ADR-0004, amendment of December 2026): records of numbers, strings,
/// enums and lists, with no way back into the run, and reading it leaves the run as it would have been.
/// </summary>
public class PlainDataTests
{
    /// <summary>The members every record has: its accessors, equality, printing, copying and deconstruction.</summary>
    private static readonly HashSet<string> RecordMembers =
        ["Equals", "GetHashCode", "ToString", "Deconstruct", "<Clone>$", "op_Equality", "op_Inequality"];

    public static TheoryData<Type> ViewerTypes => [.. Reachable(typeof(RunSnapshot), typeof(ChroniclePage))];

    [Theory]
    [MemberData(nameof(ViewerTypes))]
    public void EveryTypeAViewerReadsIsARecordWithNoBehaviourOfItsOwn(Type type)
    {
        Assert.NotNull(type.GetMethod("<Clone>$"));
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Assert.All(methods.Where(m => !m.IsSpecialName), m => Assert.Contains(m.Name, RecordMembers));
        Assert.All(methods.Where(m => m.IsSpecialName), m => Assert.True(m.Name.StartsWith("get_", StringComparison.Ordinal)
            || m.Name.StartsWith("set_", StringComparison.Ordinal) || RecordMembers.Contains(m.Name), m.Name));
    }

    [Fact]
    public void NothingAViewerReadsReachesTheRun()
    {
        var reachable = Reachable(typeof(RunSnapshot), typeof(ChroniclePage));

        Assert.DoesNotContain(typeof(Run), reachable);
        Assert.All(reachable, t => Assert.True(t.Namespace is "LotrTactics.Core.Snapshots" || t == typeof(ChroniclePage) || t == typeof(ChronicleEntry), t.FullName));
    }

    [Theory]
    [InlineData("road-to-rivendell")]
    [InlineData("helms-deep")]
    public void ARunSnapshottedAndReadEveryTickGoesAsOneNeverLookedAtGoes(string scenario)
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var watched = Start(scenario, seed);
            var unwatched = Start(scenario, seed);
            int seen = 0;
            while (!watched.IsOver)
            {
                RunJson.Write(watched.Snapshot());
                seen = watched.Chronicle.After(seen, watched.Scenario.Factions[0].Id).Seen;
                watched.SimulateTick();
            }

            while (!unwatched.IsOver)
            {
                unwatched.SimulateTick();
            }

            Assert.Equal(unwatched.Chronicle.Entries, watched.Chronicle.Entries);
            Assert.Equal(unwatched.AnchorRolls, watched.AnchorRolls);
            Assert.Equal(unwatched.Fate.Placements, watched.Fate.Placements);
            Assert.Equal((unwatched.Tick, unwatched.EndedBy), (watched.Tick, watched.EndedBy));
        }
    }

    private static Run Start(string scenario, ulong seed) =>
        scenario == "helms-deep"
            ? Run.Start(HelmsDeep.Scenario, seed, RunSnapshotTests.Fate)
            : Run.Start(Milestone.Scenario, seed, [new Placement("weathertop", +20, Tick: 2)]);

    /// <summary>
    /// The types of <paramref name="roots"/>, and of their properties and the items of their lists, as far as they reach,
    /// with the kinds of each polymorphic record, leaving out numbers, strings, enums and the lists themselves.
    /// </summary>
    private static List<Type> Reachable(params Type[] roots)
    {
        var found = new List<Type>();
        var waiting = new Queue<Type>(roots);
        while (waiting.TryDequeue(out var type))
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
            {
                waiting.Enqueue(type.GetGenericArguments()[0]);
                continue;
            }

            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || found.Contains(type))
            {
                continue;
            }

            found.Add(type);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.Name != "EqualityContract")
                {
                    waiting.Enqueue(property.PropertyType);
                }
            }

            foreach (var kind in type.Assembly.GetTypes().Where(t => t.BaseType == type))
            {
                waiting.Enqueue(kind);
            }
        }

        return found;
    }
}
