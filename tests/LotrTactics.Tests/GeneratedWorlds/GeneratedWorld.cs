using System.Globalization;
using System.Text.Json;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GeneratedWorlds;

/// <summary>
/// A world built from a seed, a size and a length, to measure what a day of a run costs (design §15, spec "Cost"). At
/// size 1 it is about the planned War of the Ring's: 150 places, 140 characters, 40 armies. A larger size has that many
/// times as many of everything but the one item, on a map that is larger and no denser. The length is only when its runs
/// end, so a longer world is the same one played on for longer.
/// </summary>
/// <remarks>
/// <para>
/// The places lie on a grid, joined to their neighbours into one network with about as many routes for each place, and
/// as long, as the slices' maps have. Each of the 15 factions (at size 1) has ten places in a row. Four in five factions
/// are on one of three sides, the north, the heart and the south, each in its own part of the map, with the heart hostile
/// to the other two. The fifth is neutral, and can be swayed.
/// </para>
/// <para>
/// Most characters hold a place of their faction's, and most armies too. In the first half year about a sixth of the
/// companies are on the move on any day: travellers, whom anchors send on from place to place, hunters, who never stop
/// searching, and envoys. A fifth of the armies set out against an enemy's place, and anchors send others out as the war
/// goes on. One traveller carries the only item, which lures those near it and is hunted, as the One Ring is. There are no
/// incidents, as the planned world has none yet.
/// </para>
/// <para>
/// It is built as the text of a scenario, its map and its calendar, so loading it tests the loader at size. Every draw
/// is keyed by what it is for (<see cref="Draw"/>), and nothing in it stands for anything in a book.
/// </para>
/// </remarks>
internal sealed class GeneratedWorld
{
    private const int PlacesPerSize = 150;
    private const int FactionsPerSize = 15;
    private const int CharactersPerSize = 140;
    private const int ArmiesPerSize = 40;
    private const int OrdersPerSize = 30;

    /// <summary>How many places each pair of travellers makes for, one after another.</summary>
    private const int Legs = 5;

    private const string ItemId = "the-item";

    private static readonly RandomStream Stream = RandomStream.Named("tests/generated-world");

    /// <summary>The side of every fifth faction, which is none.</summary>
    private const string Neutral = "neutral";

    private static readonly string[] Sides = ["north", "heart", "south"];

    private readonly KeyedRandom _random;
    private readonly int _size;
    private readonly int _days;
    private readonly int _factions;

    private GeneratedWorld(ulong seed, int size, int days)
    {
        _random = new KeyedRandom(seed);
        _size = size;
        _days = days;
        _factions = FactionsPerSize * size;
    }

    /// <summary>The world of <paramref name="seed"/> and <paramref name="size"/>, whose runs play <paramref name="days"/> days.</summary>
    public static Scenario Load(ulong seed, int size, int days)
    {
        var texts = Texts(seed, size, days);
        return ScenarioFile.Parse("scenario.json", path => texts.GetValueOrDefault(Path.GetFileName(path)));
    }

    /// <summary>The texts of the world's scenario, map and calendar files, by name.</summary>
    public static Dictionary<string, string> Texts(ulong seed, int size, int days)
    {
        var world = new GeneratedWorld(seed, size, days);
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["scenario.json"] = JsonSerializer.Serialize(world.Scenario()),
            ["map.json"] = JsonSerializer.Serialize(world.Map()),
            ["calendar.json"] = JsonSerializer.Serialize(Calendar()),
        };
    }

    private static object Calendar() =>
        new { name = "The plain count", year = Enumerable.Range(1, 12).Select(m => new { month = $"M{Text(m)}", days = 30 }) };

    /// <summary>The date of the tick <paramref name="day"/>, which the run starting on day 0 simulates.</summary>
    private static string Date(int day) => $"{Text((day % 30) + 1)} M{Text((day / 30 % 12) + 1)} {Text(1 + (day / 360))}";

    private object Map()
    {
        int places = PlacesPerSize * _size;
        int width = (int)Math.Ceiling(Math.Sqrt(places));
        var routes = new List<object>();
        for (int place = 1; place < places; place++)
        {
            int? left = place % width > 0 ? place - 1 : null;
            int? above = place >= width ? place - width : null;
            if (left is { } l && above is { } a)
            {
                // One of the two ways keeps the map in one piece, and about one place in three has the other as well.
                bool leftFirst = Draw("way", place) < 0.5;
                Join(place, leftFirst ? l : a);
                if (Draw("second way", place) < 0.35)
                {
                    Join(place, leftFirst ? a : l);
                }
            }
            else
            {
                Join(place, (left ?? above)!.Value);
            }
        }

        return new { name = "A generated country", places = Enumerable.Range(0, places).Select(p => new { id = Place(p), name = $"Place {Text(p)}" }), routes };

        void Join(int place, int other) =>
            routes.Add(new
            {
                id = $"{Place(other)}-{Place(place)}",
                between = new[] { Place(other), Place(place) },
                travelDays = (4 + Pick("travel days", 19, place, other)) / 10m,
                terrain = Pick("terrain", 2, place, other) == 0 ? "road" : "wild",
                danger = Pick("danger", 4, place, other),
            });
    }

    private object Scenario()
    {
        var characters = Enumerable.Range(0, CharactersPerSize * _size).ToList();
        return new
        {
            name = "A generated world",
            calendar = "calendar.json",
            map = "map.json",
            start = Date(0),
            sides = Sides.Select(side => new { id = side, name = side, templates = new { joins = $"{{date}}: {{faction}} join the {side}." } }),
            hostility = new[] { new[] { "north", "heart" }, new[] { "heart", "south" } },
            templates = Templates,
            factions = Enumerable.Range(0, _factions).Select(Faction),
            characters = characters.Select(Character),
            companies = Enumerable.Range(0, _factions).SelectMany(Companies),
            items = new[] { Item() },
            places = Enumerable.Range(0, PlacesPerSize * _size).Where(p => p % 10 < 8).Select(p => new { place = Place(p), owner = FactionId(p / 10), fortifications = p % 10 == 0 ? 2 : 0 }),
            armies = Enumerable.Range(0, ArmiesPerSize * _size).Select(Army),
            anchors = Enumerable.Range(0, _factions).SelectMany(Journey).Concat(Enumerable.Range(0, OrdersPerSize * _size).Select(Order)),
            detection = new { reach = 1 },
            // Neither a side with no one left nor a long quiet ends a run before its last day.
            endingRule = new { lastStandDays = _days + 1, stallDays = _days + 1 },
            endConditions = new[] { new { kind = "date", id = "the-last-day", date = Date(_days - 1), template = "{date}: the last day passes." } },
        };
    }

    private object Faction(int faction)
    {
        string side = SideOf(faction);
        return new
        {
            id = FactionId(faction),
            name = $"Faction {Text(faction)}",
            members = Enumerable.Range(0, CharactersPerSize * _size).Where(c => FactionOf(c) == faction).Select(CharacterId),
            dispositions = side == Neutral ? new Dictionary<string, int> { ["north"] = 20 } : new Dictionary<string, int> { [side] = 100 },
            leader = CharacterId(faction),
            succession = new[] { CharacterId(faction + _factions) },
            cares = new[] { Place(Capital(faction)), Place(Capital(faction) + 5) },
        };
    }

    private object Character(int character)
    {
        int faction = FactionOf(character);
        var role = RoleOf(character);
        object goal = role switch
        {
            Role.Traveller => new { kind = "reachPlace", place = Place(Leg(faction, 0)), weight = 1 },
            Role.ItemHunter => new { kind = "hunt", item = ItemId, staleAfter = 2, searchWidening = 2, weight = 1 },
            Role.Hunter => new { kind = "hunt", character = CharacterId(Traveller(EnemyOf(faction, "quarry", character))), staleAfter = 2, searchWidening = 2, weight = 1 },
            Role.Envoy => new { kind = "swayFaction", faction = FactionId(NeutralFaction(Pick("court", _factions / 5, character))), weight = 1 },
            _ => new { kind = "holdPlace", place = Place(HomeOf(character)), weight = 1 },
        };
        object ratings = new
        {
            prowess = Rating("prowess", character),
            stealth = Rating("stealth", character),
            perception = Rating("perception", character),
            leadership = Rating("leadership", character),
            persuasion = Rating("persuasion", character),
        };
        object pools = new { will = 60 + (5 * Pick("will", 9, character)), hope = 60 + (5 * Pick("hope", 9, character)) };
        string name = $"Character {Text(character)}";
        return role != Role.Traveller
            ? new { id = CharacterId(character), name, goals = new[] { goal }, ratings, pools }
            : new
            {
                id = CharacterId(character),
                name,
                goals = new[] { goal },
                ratings,
                pools,
                caution = new
                {
                    dangerWeight = 0.1,
                    hunters = new { factions = Enumerable.Range(0, _factions).Where(f => AreHostile(f, faction)).Select(FactionId), weight = 2, staleAfter = 2 },
                },
            };
    }

    /// <summary>The leader's court, the pair of travellers, and everyone else in a company of their own, each at home.</summary>
    private IEnumerable<object> Companies(int faction)
    {
        for (int character = faction; character < CharactersPerSize * _size; character += _factions)
        {
            int rank = character / _factions;
            if (rank is 0 or 5)
            {
                yield return Company(character, character + _factions);
            }
            else if (rank is not (1 or 6))
            {
                yield return Company(character);
            }
        }

        object Company(params int[] members) =>
            new { id = $"company-{Text(members[0])}", name = $"Company {Text(members[0])}", members = members.Select(CharacterId), at = Place(HomeOf(members[0])) };
    }

    /// <summary>
    /// The item its holder, a traveller of the first faction, is hunted for. It drains them slowly, and lures those near
    /// it as strongly as the One Ring does in the slices.
    /// </summary>
    private object Item() =>
        new
        {
            id = ItemId,
            name = "The item",
            holder = CharacterId(Traveller(0)),
            corruptsTo = "heart",
            effects = new object[] { new { kind = "drain", perDay = 0.05 }, new { kind = "lure", strength = 4, range = 1 } },
        };

    private object Army(int army)
    {
        int faction = army % _factions;
        int nth = army / _factions;
        int at = Capital(faction) + (3 * nth);
        bool marches = army % 5 == nth && SideOf(faction) != Neutral;
        var common = new
        {
            id = ArmyId(army),
            name = $"Army {Text(army)}",
            faction = FactionId(faction),
            strength = 500 * (1 + Pick("strength", 10, army)),
            morale = 60 + (5 * Pick("morale", 8, army)),
            at = Place(at),
            marchPace = 1 + (0.25m * Pick("pace", 3, army)),
            goals = new[]
            {
                marches
                    ? new { kind = "capturePlace", place = Place(OwnedBy(EnemyOf(faction, "target", army), "target", army)), weight = 1 }
                    : new { kind = "holdPlace", place = Place(at), weight = 1 },
            },
        };
        return nth > 0
            ? common
            : new { common.id, common.name, common.faction, common.strength, common.morale, common.at, common.marchPace, common.goals, leader = CharacterId(faction + (2 * _factions)) };
    }

    /// <summary>The anchors that send <paramref name="faction"/>'s travellers on, each from the place they have come to.</summary>
    private IEnumerable<object> Journey(int faction)
    {
        string traveller = CharacterId(Traveller(faction)), companion = CharacterId(Traveller(faction) + _factions);
        for (int leg = 0; leg < Legs; leg++)
        {
            object[] goals = [new { kind = "reachPlace", place = Place(Leg(faction, leg + 1)), weight = 1 }];
            yield return new
            {
                id = $"journey-{Text(faction)}-{Text(leg)}",
                name = $"Journey {Text(faction)}, leg {Text(leg)}",
                probability = 0.95,
                preconditions = new object[]
                {
                    new { kind = "atPlace", characters = new[] { traveller }, place = Place(Leg(faction, leg)) },
                    new { kind = "dateWindow", from = Date((leg * 36) + Pick("setting out", 36, faction, leg)) },
                },
                effects = new[]
                {
                    new { kind = "rewriteGoals", character = traveller, goals },
                    new { kind = "rewriteGoals", character = companion, goals },
                },
                template = "{date}: the travellers go on.",
            };
        }
    }

    /// <summary>An anchor that sends an army against a place of an enemy's: one every six days at size 1, for half a year.</summary>
    private object Order(int order)
    {
        int army = Pick("ordered army", ArmiesPerSize * _size, order);
        while (SideOf(army % _factions) == Neutral)
        {
            army = (army + 1) % (ArmiesPerSize * _size);
        }

        int target = OwnedBy(EnemyOf(army % _factions, "ordered target", order), "ordered target", order);
        return new
        {
            id = $"order-{Text(order)}",
            name = $"Order {Text(order)}",
            probability = 0.8,
            preconditions = new object[] { new { kind = "dateWindow", from = Date(6 * ((order % OrdersPerSize) + 1)) } },
            effects = new[]
            {
                new { kind = "rewriteArmyGoals", army = ArmyId(army), goals = new[] { new { kind = "capturePlace", place = Place(target), weight = 1 } } },
            },
            template = "{date}: an army is sent out.",
        };
    }

    private Role RoleOf(int character)
    {
        int faction = FactionOf(character);
        return (character / _factions) switch
        {
            5 or 6 => Role.Traveller,
            7 when SideOf(faction) == "heart" => Role.ItemHunter,
            7 when SideOf(faction) != Neutral => Role.Hunter,
            8 when SideOf(faction) != Neutral && faction % 3 == 0 => Role.Envoy,
            _ => Role.AtHome,
        };
    }

    /// <summary>Where a character starts: the capital, or for a character with nothing else to do, the place they hold.</summary>
    private int HomeOf(int character)
    {
        int rank = character / _factions;
        return Capital(FactionOf(character)) + (rank < 3 || RoleOf(character) != Role.AtHome ? 0 : rank - 2);
    }

    /// <summary>The place <paramref name="faction"/>'s travellers make for on a leg of their way: any on the map.</summary>
    private int Leg(int faction, int leg) => Pick("leg", PlacesPerSize * _size, faction, leg);

    /// <summary>The first of <paramref name="faction"/>'s two travellers, who travel together.</summary>
    private int Traveller(int faction) => faction + (5 * _factions);

    private int FactionOf(int character) => character % _factions;

    /// <summary>The first of the ten places in a row that are <paramref name="faction"/>'s.</summary>
    private static int Capital(int faction) => faction * 10;

    /// <summary>One of the eight places <paramref name="faction"/> owns.</summary>
    private int OwnedBy(int faction, string what, int who) => Capital(faction) + Pick(what + " place", 8, who);

    /// <summary>The side a faction starts on: the north's third of the map, then the heart's, then the south's, but for every fifth, which is neutral.</summary>
    private string SideOf(int faction) => faction % 5 == 4 ? Neutral : Sides[faction * 3 / _factions];

    private static int NeutralFaction(int nth) => (5 * nth) + 4;

    private bool AreHostile(int faction, int other) =>
        (SideOf(faction), SideOf(other)) is ("heart", "north" or "south") or ("north" or "south", "heart");

    /// <summary>A faction on a side hostile to <paramref name="faction"/>'s.</summary>
    private int EnemyOf(int faction, string what, int who)
    {
        var enemies = Enumerable.Range(0, _factions).Where(f => AreHostile(f, faction)).ToList();
        return enemies[Pick(what, enemies.Count, who)];
    }

    private int Rating(string rating, int character) => 2 + Pick(rating, 8, character);

    /// <summary>A whole number from 0 to <paramref name="below"/> less one.</summary>
    private int Pick(string what, int below, int who, int index = 0) => (int)(Draw(what, who, index) * below);

    /// <summary>The draw for <paramref name="what"/> about the one numbered <paramref name="who"/>, uniform on [0, 1).</summary>
    private double Draw(string what, int who, int index = 0) =>
        _random.Uniform(new DrawKey(Stream, EntityKey.Of(what), (ulong)who, (ulong)index));

    private static string Place(int place) => $"place-{Text(place)}";

    private static string FactionId(int faction) => $"faction-{Text(faction)}";

    private static string CharacterId(int character) => $"character-{Text(character)}";

    private static string ArmyId(int army) => $"army-{Text(army)}";

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

    private enum Role
    {
        AtHome,
        Traveller,
        ItemHunter,
        Hunter,
        Envoy,
    }

    private static object Templates { get; } = new
    {
        start = "{date}: the run starts.",
        departure = "{date}: {company} leave {from} for {to}.",
        arrival = "{date}: {company} come to {place}.",
        sightingAtPlace = "{date}: {searcher} sight {company} at {place}.",
        sightingOnRoute = "{date}: {searcher} sight {company} between {from} and {to}.",
        encounterAtPlace = "{date}: {searcher} fall upon {company} at {place}.",
        encounterOnRoute = "{date}: {searcher} fall upon {company} between {from} and {to}.",
        subdued = "{date}: {character} is taken by {company}.",
        killed = "{date}: {character} is killed by {company}.",
        escape = "{date}: {character} gets away from {company}.",
        itemTaken = "{date}: {holder} takes {item} from {character}.",
        lureAttempt = "{date}: {character} tries to take {item} from {holder}.",
        corrupted = "{date}: {character} is corrupted.",
        succession = "{date}: {character} now leads {faction}.",
        fallsBackToNeutral = "{date}: {faction} fall back to neutral.",
        armyDeparture = "{date}: {army} march from {from} for {to}.",
        armyArrival = "{date}: {army} come to {place}.",
        armySightingAtPlace = "{date}: {searcher} sight {army}, {strength} strong, at {place}.",
        armySightingOnRoute = "{date}: {searcher} sight {army}, {strength} strong, between {from} and {to}.",
        battleBegins = "{date}: battle is joined at {place}.",
        siegeBegins = "{date}: the siege of {place} begins.",
        battleEnds = "{date}: the battle at {place} ends after {days} days; the north lost {losses:north}, the heart {losses:heart} and the south {losses:south}.",
        armyDestroyed = "{date}: {army} are destroyed at {place}.",
        armyRetreats = "{date}: {army} fall back from {from} to {to}.",
        armyRouts = "{date}: {army} break and scatter at {place}.",
        killedInBattle = "{date}: {character} falls fighting {army} at {place}.",
        takenInBattle = "{date}: {character} is taken by {army} at {place}.",
        placeCaptured = "{date}: {army} take {place} for {faction}.",
        armyLeaderless = "{date}: {army} have lost {character}.",
        effectSkipped = "{date}: part of {anchor} comes to nothing for {subject}.",
    };
}
