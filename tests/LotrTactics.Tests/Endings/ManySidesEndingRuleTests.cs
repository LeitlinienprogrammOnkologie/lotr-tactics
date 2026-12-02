using LotrTactics.Core.Factions;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Endings;

/// <summary>
/// The ending rule over any number of sides (design §10, spec "The ending rule over many sides"), on the last stands of
/// three sides: the west and the east, and the north. Each test says, tick by tick, which sides have a character in play
/// at the end of the tick, as a run would after its characters have been taken, killed, swayed or freed. Last stands here
/// last 3 days, so one opened on tick 1 closes on tick 4.
/// </summary>
public class ManySidesEndingRuleTests
{
    private const int Days = 3;

    private static readonly Side West = new("west", "the West");
    private static readonly Side East = new("east", "the East");
    private static readonly Side North = new("north", "the North");

    private static readonly IReadOnlyList<Side> Three = [West, East, North];

    /// <summary>The last stands of <paramref name="sides"/>, which have a character in play while <paramref name="inPlay"/> holds them.</summary>
    private static LastStands StandsOf(HashSet<Side> inPlay, IReadOnlyList<Side>? sides = null) =>
        new(sides ?? Three, Days, inPlay.Contains);

    [Fact]
    public void ASideFallsWhenItsLastStandClosesWithNoOneInPlayAndTheRunGoesOnWhileTwoSidesStillStand()
    {
        var inPlay = new HashSet<Side>(Three);
        var stands = StandsOf(inPlay);
        Assert.Null(stands.OneTick(0));

        inPlay.Remove(West);
        for (int tick = 1; tick <= 3; tick++)
        {
            Assert.Null(stands.OneTick(tick));
            Assert.Equal(1, stands.Of(West));
            Assert.False(stands.HasFallen(West));
        }

        Assert.Null(stands.OneTick(4));
        Assert.True(stands.HasFallen(West));
        Assert.Null(stands.OneTick(200));
        Assert.Equal((false, false), (stands.HasFallen(East), stands.HasFallen(North)));
    }

    [Fact]
    public void ASideThatGainsACharacterInPlayDuringItsLastStandRevivesAndCanFallAgainLater()
    {
        var inPlay = new HashSet<Side>(Three);
        var stands = StandsOf(inPlay);
        Assert.Null(stands.OneTick(0));

        inPlay.Remove(West);
        Assert.Null(stands.OneTick(1));
        Assert.Null(stands.OneTick(2));
        inPlay.Add(West);
        Assert.Null(stands.OneTick(3));
        Assert.Null(stands.Of(West));
        Assert.Null(stands.OneTick(4));
        Assert.False(stands.HasFallen(West));

        inPlay.Remove(West);
        Assert.Null(stands.OneTick(5));
        Assert.Equal(5, stands.Of(West));
        Assert.Null(stands.OneTick(8));
        Assert.True(stands.HasFallen(West));
    }

    [Fact]
    public void WhenOnlyOneSideStillStandsItWins()
    {
        var inPlay = new HashSet<Side>(Three);
        var stands = StandsOf(inPlay);
        inPlay.Remove(West);
        Assert.Null(stands.OneTick(0));
        inPlay.Remove(North);
        Assert.Null(stands.OneTick(1));
        Assert.Null(stands.OneTick(3));

        Assert.True(stands.HasFallen(West));
        Assert.Equal("east-wins", stands.OneTick(4));
        Assert.True(stands.HasFallen(North));
    }

    [Fact]
    public void TwoSidesFallingOnOneTickLeaveTheThirdTheWin()
    {
        var inPlay = new HashSet<Side>(Three);
        var stands = StandsOf(inPlay);
        Assert.Null(stands.OneTick(0));

        inPlay.ExceptWith([East, North]);
        Assert.Null(stands.OneTick(1));
        Assert.Null(stands.OneTick(3));

        Assert.Equal("west-wins", stands.OneTick(4));
    }

    [Fact]
    public void WhenEverySideFallsOnOneTickTheRunIsADraw()
    {
        var inPlay = new HashSet<Side>(Three);
        var stands = StandsOf(inPlay);
        Assert.Null(stands.OneTick(0));

        inPlay.Clear();
        Assert.Null(stands.OneTick(1));
        Assert.Null(stands.OneTick(3));

        Assert.Equal(EndingRule.Draw, stands.OneTick(4));
        Assert.All(Three, side => Assert.True(stands.HasFallen(side)));
    }

    [Fact]
    public void WhenALastStandClosesWhileTheOnlyOtherSideStillStandingIsEmptyTooTheRunIsADraw()
    {
        // The west falls first while the east and the north stand on. Then the east loses its last character, and the
        // north a day later: when the east's last stand closes, the north is left with no one, and does not win.
        var inPlay = new HashSet<Side>(Three);
        var stands = StandsOf(inPlay);
        inPlay.Remove(West);
        Assert.Null(stands.OneTick(0));
        Assert.Null(stands.OneTick(3));
        Assert.True(stands.HasFallen(West));

        inPlay.Remove(East);
        Assert.Null(stands.OneTick(4));
        inPlay.Remove(North);
        Assert.Null(stands.OneTick(5));
        Assert.Null(stands.OneTick(6));

        Assert.Equal(EndingRule.Draw, stands.OneTick(7));
        Assert.Equal(5, stands.Of(North));
    }

    [Fact]
    public void WhileTwoSidesStillStandTheRunGoesOnEvenIfOneOfThemIsInItsLastStand()
    {
        // The west falls while the east is in its last stand: the north does not win, and the east revives.
        var inPlay = new HashSet<Side>(Three);
        var stands = StandsOf(inPlay);
        inPlay.Remove(West);
        Assert.Null(stands.OneTick(0));
        inPlay.Remove(East);
        Assert.Null(stands.OneTick(1));
        Assert.Null(stands.OneTick(3));
        Assert.True(stands.HasFallen(West));

        inPlay.Add(East);
        Assert.Null(stands.OneTick(4));
        Assert.Null(stands.Of(East));
        Assert.Null(stands.OneTick(100));
    }

    [Fact]
    public void ASideNoOneHasStoodForCannotFallNorWin()
    {
        // No one starts on the north. The west falls, which leaves the east the only side that can fall still standing.
        var inPlay = new HashSet<Side>([West, East]);
        var stands = StandsOf(inPlay);
        Assert.Null(stands.OneTick(0));
        Assert.Null(stands.Of(North));

        inPlay.Remove(West);
        Assert.Null(stands.OneTick(1));
        Assert.Null(stands.OneTick(3));

        Assert.Equal("east-wins", stands.OneTick(4));
        Assert.Equal((false, null), (stands.HasFallen(North), stands.Of(North)));
    }

    [Fact]
    public void ASideThatGainsItsFirstCharacterDuringARunCanFallFromThenOn()
    {
        // The north gains a character on tick 2, as a faction joins it, and loses it on tick 3. While its last stand is
        // open, the west falls and the east still stands, so the run goes on. When the north's closes, the east wins.
        var inPlay = new HashSet<Side>([West, East]);
        var stands = StandsOf(inPlay);
        Assert.Null(stands.OneTick(0));
        inPlay.Remove(West);
        Assert.Null(stands.OneTick(1));
        inPlay.Add(North);
        Assert.Null(stands.OneTick(2));
        inPlay.Remove(North);
        Assert.Null(stands.OneTick(3));

        Assert.Null(stands.OneTick(4));
        Assert.True(stands.HasFallen(West));
        Assert.Equal(3, stands.Of(North));
        Assert.Null(stands.OneTick(5));
        Assert.Equal("east-wins", stands.OneTick(6));
    }

    [Fact]
    public void AFallenSideStaysFallenThoughItGainsACharacterAgain()
    {
        // The west falls, then gets a character back, as a captive escapes. When the north falls, the east wins.
        var inPlay = new HashSet<Side>(Three);
        var stands = StandsOf(inPlay);
        inPlay.Remove(West);
        Assert.Null(stands.OneTick(0));
        Assert.Null(stands.OneTick(3));
        inPlay.Add(West);
        inPlay.Remove(North);
        Assert.Null(stands.OneTick(4));

        Assert.Equal(0, stands.Of(West));
        Assert.True(stands.HasFallen(West));
        Assert.Equal("east-wins", stands.OneTick(7));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void WithTwoSidesHostileToEachOtherTheRuleIsTheTwoSideRuleItAlwaysWas(int days)
    {
        // Over many random courses of two sides losing and regaining their characters, the rule ends each run on the
        // tick and with the ending the old two-side rule did: the first side, in declaration order, whose last stand
        // closes leaves the other side the win if it has a character in play, and a draw if not.
        IReadOnlyList<Side> two = [West, East];
        var random = new KeyedRandom(seed: 4);
        var stream = RandomStream.Named("ending rule test");
        ulong draws = 0;
        bool OneIn(int n) => random.Uniform(new DrawKey(stream, 0, 0, draws++)) * n < 1;
        for (int course = 0; course < 2000; course++)
        {
            var inPlay = new HashSet<Side>(two.Where(_ => !OneIn(4)));
            var stands = new LastStands(two, days, inPlay.Contains);
            var old = new TwoSideRule(two, days, inPlay.Contains);
            for (int tick = 0; tick < 60; tick++)
            {
                foreach (var side in two)
                {
                    if (OneIn(5) && !inPlay.Remove(side))
                    {
                        inPlay.Add(side);
                    }
                }

                string? expected = old.OneTick(tick);
                Assert.Equal(expected, stands.OneTick(tick));
                Assert.All(two, side => Assert.Equal(old.LastStandOf(side), stands.Of(side)));
                if (expected is not null)
                {
                    break;
                }
            }
        }
    }

    /// <summary>The ending rule's last stands as they were for exactly two sides, hostile to each other.</summary>
    private sealed class TwoSideRule(IReadOnlyList<Side> sides, int days, Func<Side, bool> inPlay)
    {
        private readonly Dictionary<Side, bool> _hasStood = sides.ToDictionary(s => s, inPlay);
        private readonly Dictionary<Side, int> _lastStands = [];

        public int? LastStandOf(Side side) => _lastStands.TryGetValue(side, out int since) ? since : null;

        public string? OneTick(int tick)
        {
            foreach (var side in sides)
            {
                if (inPlay(side))
                {
                    _hasStood[side] = true;
                    _lastStands.Remove(side);
                }
                else if (_hasStood[side])
                {
                    _lastStands.TryAdd(side, tick);
                }
            }

            foreach (var side in sides)
            {
                if (_lastStands.TryGetValue(side, out int since) && tick - since >= days)
                {
                    var other = sides.Single(s => s != side);
                    return inPlay(other) ? EndingRule.Wins(other) : EndingRule.Draw;
                }
            }

            return null;
        }
    }
}
