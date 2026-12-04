using System.Text.Json.Serialization;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Loads a scenario file. Its shape so far:
/// <code>
/// {
///   "name": "...",
///   "calendar": "../calendars/shire-reckoning.json",   // relative to the scenario file
///   "map": "../maps/....json",                          // optional, relative to the scenario file
///   "start": "23 September 3018",                       // a date on that calendar
///   "files": [ "factions.json", ... ],                  // optional: more files with parts of the lists below, see ScenarioFile.ListedFiles.cs
///   "sides": [ ... ], "hostility": [ ... ],             // the sides and which are hostile: see ScenarioFile.Sides.cs
///   "templates": {
///     "start": "{date}: ...",
///     "departure": "{date}: {company} ... {from} ... {to}.",  // required when there are companies
///     "arrival": "{date}: {company} ... {place}.",            // required when there are companies
///     "sightingAtPlace": "{date}: {searcher} ... {company} ... {place}.",        // required when there are factions
///     "sightingOnRoute": "{date}: {searcher} ... {company} ... {from} ... {to}." // required when there are factions
///     // and five templates for encounters and changes of state, required when a character is on a side or can be put on one: see ScenarioFile.Sides.cs
///     // and the templates anchor effects need: see ScenarioFile.AnchorEffects.cs
///     // and two templates for armies marching, required when there are armies: see ScenarioFile.Armies.cs
///     // and five templates for battles, required when there are armies: see ScenarioFile.Battles.cs
///     // and one for sieges, required when there are armies and a fortified place: see ScenarioFile.Battles.cs
///     // and one for a place changing owner, required when there are armies: see ScenarioFile.Captures.cs
///     // and one for a faction's leader being succeeded, required when a faction has a leader: see ScenarioFile.Succession.cs
///     // and one for a dominated character going free, required when a character starts dominated: see ScenarioFile.Domination.cs
///   },
///   "characters": [ {
///     "id": "...", "name": "...",
///     "faction": "faction-id",                          // optional: their main faction; see ScenarioFile.MainFactions.cs
///     "goals": [                                        // optional
///       { "kind": "reachPlace", "place": "...", "weight": 1 },
///       { "kind": "holdPlace", "place": "...", "weight": 1 },      // and "capturePlace" and "protectPlace": see ScenarioFile.PlaceGoals.cs
///       { "kind": "hunt", "character": "...", "staleAfter": 2, "searchWidening": 1, "weight": 1 }, // see HuntGoal
///       { "kind": "hunt", "item": "...", "staleAfter": 2, "searchWidening": 1, "weight": 1 },      // see HuntItemGoal
///       { "kind": "swayFaction", "faction": "...", "weight": 1 }  // see ScenarioFile.Envoys.cs
///     ],
///     "ratings": { "prowess": 1-10, "stealth": ..., "perception": ..., "leadership": ..., "persuasion": ... },  // optional, each defaults to 5
///     "caution": { ... }, "routePreferences": [ ... ],  // optional, see ScenarioFile.Caution.cs
///     "disposition": -100 to 100,                       // optional, 0 by default; only for a character in no faction
///     "pools": { "will": 0-100, "hope": 0-100 },        // optional, each starts at 100 by default; see ScenarioFile.Pools.cs
///     "dominatedBy": "character-id"                     // optional: starts the run dominated; see ScenarioFile.Domination.cs
///   } ],
///   "companies": [ { "id": "...", "name": "...", "members": [ "character-id", ... ], "at": "place-id" } ],
///   "factions": [ { "id": "...", "name": "...", "disposition": -100 to 100,  // optional, 0 by default: toward the first side
///                   "members": [ "character-id", ... ], // only where no character names their "faction"; see ScenarioFile.MainFactions.cs
///                   "fixed": true } ],                 // optional, false by default: nothing in a run moves its disposition
///                                                       // and an optional "leader" and "succession": see ScenarioFile.Succession.cs
///                                                       // and an optional "resistance": see ScenarioFile.Envoys.cs
///                                                       // and an optional "cares": see ScenarioFile.Cares.cs
///   "endConditions": [                                  // optional: the ending rule ends every run in any case
///     { "kind": "date", "id": "...", "date": "30 October 3018", "template": "{date}: ..." },
///     { "kind": "reaches", "id": "...", "character": "...", "place": "...", "template": "{date}: {character} ... {place}." },
///     { "kind": "heldBy", ... },                        // see ScenarioFile.Items.cs
///     { "kind": "ownedBy", ... }, { "kind": "armiesBroken", ... }  // see ScenarioFile.ArmyEndConditions.cs
///   ],
///   "items": [ ... ],                                   // optional, see ScenarioFile.Items.cs
///   "places": [ ... ],                                  // optional: owners and fortifications, see ScenarioFile.Places.cs
///   "armies": [ ... ],                                  // optional, see ScenarioFile.Armies.cs
///   "anchors": [ ... ],                                 // optional, see ScenarioFile.Anchors.cs
///   "fate": { "budget": 12, "costPer10Points": 1 },     // optional, or with "odds": see ScenarioFile.Fate.cs
///   "detection": { "reach": 1, ... },                   // optional, see ScenarioFile.Detection.cs
///   "contests": { "steepness": 0.5 },                   // optional, see ScenarioFile.Contests.cs
///   "battles": { ... },                                 // optional, see ScenarioFile.Battles.cs
///   "sway": { ... },                                    // optional, see ScenarioFile.Sway.cs
///   "incidents": { "file": "../incidents/....json", "dailyChance": 0.15, "cooldown": 5 },  // optional, see ScenarioFile.Incidents.cs
///   "verdicts": [ ... ],                                // optional: what decides the war for a side, see ScenarioFile.Verdicts.cs
///   "endingRule": { ... }                               // optional unless its runs can reach it, see ScenarioFile.EndingRule.cs
/// }
/// </code>
/// Every character must be in exactly one company, and at most one faction.
/// </summary>
public static partial class ScenarioFile
{
    private static readonly ScenarioJson Context = new(DataFile.NewOptions());

    /// <exception cref="ScenarioException">The file, or a file it references, is missing or invalid.</exception>
    public static Scenario Load(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        return Parse(path, DataFile.ReadFile);
    }

    /// <summary>
    /// The full path of the file that the scenario file <paramref name="name"/> references as <paramref name="reference"/>,
    /// such as its calendar or map: the reference resolved against the directory of <paramref name="name"/>. It is the
    /// path <see cref="Parse"/> asks its reader for, so a reader that has the files ready can be filled in advance.
    /// </summary>
    public static string Resolve(string name, string reference)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(reference);

        return DataFile.Resolve(name, reference);
    }

    /// <summary>
    /// The full paths of the files the scenario file <paramref name="name"/>, whose text is <paramref name="text"/>,
    /// references, in the order <see cref="Parse"/> reads them after it: its calendar, its map, the files it lists
    /// (ScenarioFile.ListedFiles.cs) and its incidents file. They reference no files themselves, so a reader that has these
    /// and the scenario's own text has everything, without listing a folder.
    /// </summary>
    /// <exception cref="ScenarioException">The scenario file is no JSON, or not of a scenario's shape.</exception>
    public static IReadOnlyList<string> References(string name, string text)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(text);

        var data = DataFile.Parse(name, text, "scenario", Context.ScenarioData);
        string?[] references = [data.Calendar, data.Map, .. data.Files ?? [], data.Incidents?.File];
        return [.. references.OfType<string>().Select(reference => Resolve(name, reference))];
    }

    /// <summary>
    /// Reads the scenario file <paramref name="name"/>, and the files it references, through <paramref name="read"/>, which
    /// gives the text of the file at a path, or null if there is no such file. It is asked for <paramref name="name"/> first,
    /// then for each of its <see cref="References"/>, in order.
    /// </summary>
    /// <exception cref="ScenarioException">The file, or a file it references, is missing or invalid.</exception>
    public static Scenario Parse(string name, Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(read);

        var data = DataFile.Parse(name, DataFile.Text(read, name, "scenario"), "scenario", Context.ScenarioData);
        var calendar = CalendarFile.Read(Resolve(name, data.Calendar), read);
        var map = data.Map is { } mapFile ? MapFile.Read(Resolve(name, mapFile), read) : Map.Empty;
        try
        {
            data = WithListedFiles(name, data, read);
            var sides = SidesOf(data.Sides, data.Hostility);
            var incidents = ReadIncidents(name, data.Incidents, read, map, sides);
            var characters = Characters(data.Characters ?? [], map, [.. (data.Factions ?? []).Select(f => f.Id)], sides);
            var companies = Companies(data.Companies ?? [], characters, map);
            var factions = Factions(data.Factions ?? [], data.Characters ?? [], characters, sides);
            CheckOwnDispositions(data.Characters ?? [], factions);
            CheckDominators(characters, companies, factions, sides);
            var templates = WithEncounterTemplates(
                Templates(data.Templates, companies.Count > 0, factions.Count > 0), data.Templates, HasSides(characters, factions, sides));
            templates = WithDominationTemplate(templates, data.Templates, characters);
            var items = Items(data.Items ?? [], characters, map, sides);
            CheckHuntedItems(characters, items);
            templates = WithItemTemplates(templates, data.Templates, items.Count > 0);
            templates = WithWillTemplates(templates, data.Templates, characters, items);
            CheckSpentWillsNameASide(characters, items);
            templates = WithWornTemplate(templates, data.Templates, items);
            CheckSignalledFactions(items, factions);
            CheckBound(items, factions);
            templates = WithLureTemplates(templates, data.Templates, items);
            factions = WithBelievedHolders(factions, data.Factions ?? [], items, characters);
            factions = WithLeaders(factions, data.Factions ?? [], characters);
            factions = WithResistances(factions, data.Factions ?? []);
            factions = WithCares(factions, data.Factions ?? [], map);
            templates = WithSuccessionTemplate(templates, data.Templates, factions);
            var anchors = Anchors(data.Anchors ?? [], calendar, characters, map, items, factions, sides);
            CheckSwayGoals(characters, anchors, factions);
            templates = WithAnchorTemplates(templates, data.Templates, anchors);
            CheckGaveUpTemplate(templates, characters, items, anchors);
            templates = WithHostilityTemplates(templates, data.Templates, anchors);
            string? movedBy = WhatMovesADisposition(characters, anchors, factions);
            templates = WithJoinTemplates(templates, data.Templates, data.Sides!, sides, movedBy);
            string? onSidesBy = WhatPutsCharactersOnASide(characters, factions, items, anchors, sides, movedBy);
            CheckEncounterTemplates(templates, onSidesBy);
            List<string> factionIds = [.. factions.Select(f => f.Id)];
            var places = Places(data.Places ?? [], factionIds, map);
            var armies = Armies(data.Armies ?? [], factionIds, [.. characters.Select(c => c.Id)], companies, map);
            CheckArmyEffects(anchors, armies, companies);
            CheckCaptureGoals(characters, armies, anchors, places, factions, sides, movedBy);
            CheckArmyPreconditions(anchors, armies);
            CheckArmyLeaders(anchors, armies, characters, companies, factions, sides, movedBy);
            templates = WithArmyTemplates(templates, data.Templates, armies.Count > 0 || AddsArmies(anchors));
            templates = WithBattleTemplates(templates, data.Templates, armies.Count > 0 || AddsArmies(anchors), sides);
            templates = WithSiegeTemplate(templates, data.Templates, armies.Count > 0 || AddsArmies(anchors), places);
            templates = WithBattleRiskTemplates(
                templates, data.Templates, armies.Count > 0 || AddsArmies(anchors), HasSides(characters, factions, sides) || onSidesBy is not null);
            templates = WithArmyEffectTemplates(templates, data.Templates, anchors);
            templates = WithLeaderTemplate(templates, data.Templates, anchors, armies);
            templates = WithCaptureTemplate(templates, data.Templates, armies.Count > 0 || AddsArmies(anchors));
            templates = WithBoundTemplates(templates, data.Templates, items);
            templates = WithReturnedTemplate(templates, data.Templates, items);
            // Where each element is written is the loader's alone, so the scenario gets plain lists.
            var scenario = new Scenario(
                data.Name,
                calendar,
                At("start", () => calendar.Parse(data.Start)),
                templates,
                EndConditions(data.EndConditions ?? [], calendar, characters, map, items, new(factions, places, armies, anchors, sides)),
                map,
                characters.ToList(),
                companies.ToList(),
                factions.ToList())
            {
                Sides = sides,
                Anchors = anchors.ToList(),
                Fate = Fate(data.Fate, anchors),
                Items = items.ToList(),
                DetectionReach = DetectionReach(data.Detection),
                SightingNews = SightingNews(data.Detection),
                ContestCurve = ContestCurve(data.Contests),
                Battles = Battles(data.Battles),
                Sway = Sway(data.Sway),
                Places = places,
                Armies = armies.ToList(),
                Incidents = IncidentRulesOf(data.Incidents, incidents),
            };
            scenario = scenario with { EndingRule = EndingRule(data.EndingRule, data.Sides!, scenario, onSidesBy) };
            return scenario with { Verdicts = Verdicts(data.Verdicts ?? [], scenario) };
        }
        catch (FormatException e)
        {
            throw new ScenarioException($"The scenario file '{name}' is not valid: {e.Message}", e);
        }
    }

    private static ScenarioTemplates Templates(TemplatesData data, bool hasCompanies, bool hasFactions)
    {
        const string companies = "companies", factions = "factions";
        return new ScenarioTemplates(
            At("templates.start", () => ChronicleTemplate.Parse(data.Start, ChronicleSlots.Date).As("start")),
            Optional("departure", data.Departure, hasCompanies, companies, ChronicleSlots.Date, ChronicleSlots.Company, ChronicleSlots.From, ChronicleSlots.To),
            Optional("arrival", data.Arrival, hasCompanies, companies, ChronicleSlots.Date, ChronicleSlots.Company, ChronicleSlots.Place),
            Optional(
                "sightingAtPlace", data.SightingAtPlace, hasFactions, factions,
                ChronicleSlots.Date, ChronicleSlots.Searcher, ChronicleSlots.Company, ChronicleSlots.Place),
            Optional(
                "sightingOnRoute", data.SightingOnRoute, hasFactions, factions,
                ChronicleSlots.Date, ChronicleSlots.Searcher, ChronicleSlots.Company, ChronicleSlots.From, ChronicleSlots.To));

        static ChronicleTemplate? Optional(string key, string? text, bool needed, string because, params string[] slots) =>
            text is not null ? At($"templates.{key}", () => ChronicleTemplate.Parse(text, slots).As(key))
            : needed ? throw new FormatException($"templates.{key} is needed, because the scenario has {because}.")
            : null;
    }

    /// <param name="characterData">The scenario's characters as they are written, who may name their factions (ScenarioFile.MainFactions.cs).</param>
    private static ScenarioList<Faction> Factions(
        ScenarioList<FactionData> data, ScenarioList<CharacterData> characterData, List<Character> characters, Sides sides)
    {
        CheckMainFactions(data, characterData);
        var factions = new List<Faction>();
        var seen = new SeenIds();
        var factionOf = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < data.Count; i++)
        {
            string where = data.WhereIs(i);
            var faction = data[i];
            seen.Add(faction.Id, where);

            var members = faction.Members ?? CharactersNaming(faction.Id, characterData);
            foreach (string member in members)
            {
                _ = CharacterIn(characters, member, $"{where}.members");
                if (!factionOf.TryAdd(member, faction.Id))
                {
                    throw new FormatException($"{where}.members names '{member}', who is already in the faction '{factionOf[member]}'.");
                }
            }

            factions.Add(new Faction(faction.Id, faction.Name, members)
            {
                Dispositions = DispositionsOf(faction.Disposition, faction.Dispositions, sides, where),
                Fixed = faction.Fixed,
            });
        }

        return data.As(factions);
    }

    /// <param name="factions">The ids of every faction in the scenario.</param>
    private static ScenarioList<Character> Characters(ScenarioList<CharacterData> data, Map map, IReadOnlyList<string> factions, Sides sides)
    {
        var ids = data.Select(c => c.Id).ToList();
        var characters = new List<Character>();
        var seen = new SeenIds();
        for (int i = 0; i < data.Count; i++)
        {
            string where = data.WhereIs(i);
            var character = data[i];
            seen.Add(character.Id, where);

            var goals = (character.Goals ?? []).Select((goal, g) => ToGoal(goal, $"{where}.goals[{g}]", character.Id, ids, map)).ToList();
            characters.Add(new Character(character.Id, character.Name, goals, ToRatings(character.Ratings, $"{where}.ratings"))
            {
                Caution = ToCaution(character.Caution, $"{where}.caution", factions),
                RoutePreferences = ToRoutePreferences(character.RoutePreferences, $"{where}.routePreferences", map),
                Dispositions = DispositionsOf(character.Disposition, character.Dispositions, sides, where),
                Pools = ToPools(character.Pools, $"{where}.pools"),
                DominatedBy = character.DominatedBy,
            });
        }

        return data.As(characters);
    }

    private static Ratings ToRatings(RatingsData? data, string where)
    {
        return data is null
            ? Ratings.Default
            : new Ratings(
                Rating(data.Prowess, "prowess"),
                Rating(data.Stealth, "stealth"),
                Rating(data.Perception, "perception"),
                Rating(data.Leadership, "leadership"),
                Rating(data.Persuasion, "persuasion"));

        int Rating(int? value, string name) =>
            value switch
            {
                null => Ratings.Unrated,
                >= Ratings.Lowest and <= Ratings.Highest => value.Value,
                _ => throw new FormatException($"{where}.{name} must be from {Ratings.Lowest} to {Ratings.Highest}, but is {value}."),
            };
    }

    /// <param name="owner">The id of the character whose goal this is.</param>
    /// <param name="characters">The ids of every character in the scenario.</param>
    private static Goal ToGoal(GoalData data, string where, string owner, List<string> characters, Map map)
    {
        if (!(data.Weight > 0))
        {
            throw new FormatException($"{where}.weight must be more than 0, but is {data.Weight}.");
        }

        return data switch
        {
            ReachPlaceGoalData reach => new ReachPlaceGoal(PlaceOn(map, reach.Place, $"{where}.place"), reach.Weight),
            HoldPlaceGoalData hold => new HoldPlaceGoal(PlaceOn(map, hold.Place, $"{where}.place"), hold.Weight),
            CapturePlaceGoalData capture => new CapturePlaceGoal(CapturablePlaceOn(map, capture.Place, $"{where}.place"), capture.Weight),
            ProtectPlaceGoalData protect => new ProtectPlaceGoal(PlaceOn(map, protect.Place, $"{where}.place"), protect.Weight),
            HuntGoalData hunt => ToHuntGoal(hunt, where, owner, characters),
            SwayFactionGoalData sway => new SwayFactionGoal(sway.Faction, sway.Weight),
            _ => throw new FormatException($"{where} has a kind this version cannot read."),
        };
    }

    /// <summary>A hunt for a character, or for an item, whose id <see cref="CheckHuntedItems"/> checks once items are read.</summary>
    private static Goal ToHuntGoal(HuntGoalData hunt, string where, string owner, List<string> characters)
    {
        if ((hunt.Character is null) == (hunt.Item is null))
        {
            throw new FormatException($"{where} must name either a \"character\" or an \"item\" to hunt.");
        }

        if (hunt.Character is not null && !characters.Contains(hunt.Character, StringComparer.Ordinal))
        {
            throw new FormatException($"{where}.character names '{hunt.Character}', who is not one of the scenario's characters.");
        }

        if (string.Equals(hunt.Character, owner, StringComparison.Ordinal))
        {
            throw new FormatException($"{where}.character names '{owner}', who cannot hunt themselves.");
        }

        if (hunt.StaleAfter < 0)
        {
            throw new FormatException($"{where}.staleAfter must be 0 or more, but is {hunt.StaleAfter}.");
        }

        if (!(hunt.SearchWidening > 0))
        {
            throw new FormatException($"{where}.searchWidening must be more than 0, but is {hunt.SearchWidening}.");
        }

        return hunt.Item is { } item
            ? new HuntItemGoal(item, hunt.StaleAfter, hunt.SearchWidening, hunt.Weight)
            : new HuntGoal(hunt.Character!, hunt.StaleAfter, hunt.SearchWidening, hunt.Weight);
    }

    private static ScenarioList<Company> Companies(ScenarioList<CompanyData> data, ScenarioList<Character> characters, Map map)
    {
        var companies = new List<Company>();
        var seen = new SeenIds();
        var companyOf = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < data.Count; i++)
        {
            string where = data.WhereIs(i);
            var company = data[i];
            seen.Add(company.Id, where);

            if (company.Members.Count == 0)
            {
                throw new FormatException($"{where}.members must name at least one character.");
            }

            foreach (string member in company.Members)
            {
                if (!characters.Exists(c => string.Equals(c.Id, member, StringComparison.Ordinal)))
                {
                    throw new FormatException($"{where}.members names '{member}', who is not one of the scenario's characters.");
                }

                if (!companyOf.TryAdd(member, company.Id))
                {
                    throw new FormatException($"{where}.members names '{member}', who is already in the company '{companyOf[member]}'.");
                }
            }

            var at = new AtPlace(PlaceOn(map, company.At, $"{where}.at"));
            companies.Add(new Company(company.Id, company.Name, company.Members, at));
        }

        for (int i = 0; i < characters.Count; i++)
        {
            if (!companyOf.ContainsKey(characters[i].Id))
            {
                throw new FormatException($"{characters.InFile(i)}The character '{characters[i].Id}' is in no company. A character travelling alone is a company of one.");
            }
        }

        return data.As(companies);
    }

    /// <param name="war">The factions, places, armies and anchors the end conditions on the war refer to.</param>
    private static List<EndCondition> EndConditions(
        IReadOnlyList<EndConditionData> data, Calendar calendar, List<Character> characters, Map map, List<Item> items, War war)
    {
        var conditions = new List<EndCondition>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"endConditions[{i}]";
            EndCondition condition = data[i] switch
            {
                DateEndConditionData date => new DateEndCondition(
                    date.Id,
                    At($"{where}.date", () => calendar.Parse(date.Date)),
                    At($"{where}.template", () => ChronicleTemplate.Parse(date.Template, ChronicleSlots.Date).As("ending"))),
                ReachesEndConditionData reaches => new ReachesEndCondition(
                    reaches.Id,
                    CharacterIn(characters, reaches.Character, $"{where}.character"),
                    PlaceOn(map, reaches.Place, $"{where}.place"),
                    At($"{where}.template", () => ChronicleTemplate.Parse(
                        reaches.Template, ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Place).As("ending"))),
                HeldByEndConditionData heldBy => HeldBy(heldBy, where, items, war.Sides),
                OwnedByEndConditionData ownedBy => OwnedBy(ownedBy, where, war.Factions, map, war.Places, war.Sides),
                ArmiesBrokenEndConditionData broken => ArmiesBroken(broken, where, war.Factions, war.Armies, war.Anchors),
                _ => throw new FormatException($"{where} has a kind this version cannot read."),
            };

            if (UniqueIds.Problem(condition.Id, where, seen.Add) is { } problem)
            {
                throw new FormatException(problem);
            }

            conditions.Add(condition);
        }

        return conditions;
    }

    private static string CharacterIn(List<Character> characters, string character, string where) =>
        characters.Exists(c => string.Equals(c.Id, character, StringComparison.Ordinal))
            ? character
            : throw new FormatException($"{where} names '{character}', who is not one of the scenario's characters.");

    private static string PlaceOn(Map map, string place, string where) =>
        map.HasPlace(place) ? place : throw new FormatException($"{where} names '{place}', which is not a place on the map '{map.Name}'.");

    /// <summary>Runs <paramref name="read"/>, prefixing any format error with where in the file it happened.</summary>
    private static T At<T>(string where, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (FormatException e)
        {
            throw new FormatException($"{where}: {e.Message}", e);
        }
    }

    private sealed record ScenarioData(
        string Name,
        string Calendar,
        string Start,
        TemplatesData Templates,
        IReadOnlyList<SideData>? Sides = null,
        IReadOnlyList<IReadOnlyList<string>>? Hostility = null,
        IReadOnlyList<EndConditionData>? EndConditions = null,
        string? Map = null,
        ScenarioList<CharacterData>? Characters = null,
        ScenarioList<CompanyData>? Companies = null,
        ScenarioList<FactionData>? Factions = null,
        ScenarioList<AnchorData>? Anchors = null,
        FateData? Fate = null,
        ScenarioList<ItemData>? Items = null,
        EndingRuleData? EndingRule = null,
        DetectionData? Detection = null,
        ContestsData? Contests = null,
        ScenarioList<PlaceData>? Places = null,
        ScenarioList<ArmyData>? Armies = null,
        BattlesData? Battles = null,
        SwayData? Sway = null,
        IncidentsSectionData? Incidents = null,
        IReadOnlyList<string>? Files = null,
        IReadOnlyList<VerdictData>? Verdicts = null);

    private sealed record TemplatesData(
        string Start,
        string? Departure = null,
        string? Arrival = null,
        string? SightingAtPlace = null,
        string? SightingOnRoute = null,
        string? EncounterAtPlace = null,
        string? EncounterOnRoute = null,
        string? Subdued = null,
        string? Killed = null,
        string? Escape = null,
        string? ItemTaken = null,
        string? Corrupted = null,
        string? Claim = null,
        string? Worn = null,
        string? LureAttempt = null,
        string? GaveUp = null,
        string? Restored = null,
        string? DominationEnds = null,
        string? EffectSkipped = null,
        string? ArmyAppears = null,
        string? ArmyRemoved = null,
        string? ArmyDeparture = null,
        string? ArmyArrival = null,
        string? ArmyLeaderless = null,
        string? Succession = null,
        string? BattleBegins = null,
        string? SiegeBegins = null,
        string? BattleEnds = null,
        string? ArmyDestroyed = null,
        string? ArmyRetreats = null,
        string? ArmyRouts = null,
        string? KilledInBattle = null,
        string? TakenInBattle = null,
        string? ArmySightingAtPlace = null,
        string? ArmySightingOnRoute = null,
        string? PlaceCaptured = null,
        string? FallsBackToNeutral = null,
        string? BecomeHostile = null,
        string? MakePeace = null,
        string? BoundKilled = null,
        string? BoundMoraleLost = null,
        string? ReturnedToMaker = null);

    private sealed record FactionData(
        string Id, string Name, IReadOnlyList<string>? Members = null, int? Disposition = null, FactionBeliefsData? Beliefs = null,
        string? Leader = null, IReadOnlyList<string>? Succession = null, bool Fixed = false, int? Resistance = null,
        IReadOnlyList<string>? Cares = null, IReadOnlyDictionary<string, int>? Dispositions = null);

    private sealed record CharacterData(
        string Id,
        string Name,
        IReadOnlyList<GoalData>? Goals = null,
        RatingsData? Ratings = null,
        CautionData? Caution = null,
        IReadOnlyList<RoutePreferenceData>? RoutePreferences = null,
        int? Disposition = null,
        PoolsData? Pools = null,
        string? DominatedBy = null,
        IReadOnlyDictionary<string, int>? Dispositions = null,
        string? Faction = null);

    private sealed record RatingsData(int? Prowess = null, int? Stealth = null, int? Perception = null, int? Leadership = null, int? Persuasion = null);

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(ReachPlaceGoalData), "reachPlace")]
    [JsonDerivedType(typeof(HuntGoalData), "hunt")]
    [JsonDerivedType(typeof(HoldPlaceGoalData), "holdPlace")]
    [JsonDerivedType(typeof(CapturePlaceGoalData), "capturePlace")]
    [JsonDerivedType(typeof(ProtectPlaceGoalData), "protectPlace")]
    [JsonDerivedType(typeof(SwayFactionGoalData), "swayFaction")]
    private abstract record GoalData(double Weight);

    private sealed record ReachPlaceGoalData(string Place, double Weight) : GoalData(Weight);

    private sealed record HoldPlaceGoalData(string Place, double Weight) : GoalData(Weight);

    private sealed record CapturePlaceGoalData(string Place, double Weight) : GoalData(Weight);

    private sealed record ProtectPlaceGoalData(string Place, double Weight) : GoalData(Weight);

    private sealed record HuntGoalData(int StaleAfter, double SearchWidening, double Weight, string? Character = null, string? Item = null)
        : GoalData(Weight);

    private sealed record CompanyData(string Id, string Name, IReadOnlyList<string> Members, string At);

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(DateEndConditionData), "date")]
    [JsonDerivedType(typeof(ReachesEndConditionData), "reaches")]
    [JsonDerivedType(typeof(HeldByEndConditionData), "heldBy")]
    [JsonDerivedType(typeof(OwnedByEndConditionData), "ownedBy")]
    [JsonDerivedType(typeof(ArmiesBrokenEndConditionData), "armiesBroken")]
    private abstract record EndConditionData(string Id, string Template);

    private sealed record DateEndConditionData(string Id, string Date, string Template) : EndConditionData(Id, Template);

    private sealed record ReachesEndConditionData(string Id, string Character, string Place, string Template) : EndConditionData(Id, Template);

    /// <summary>
    /// The source-generated metadata for reading a scenario file, used with <see cref="DataFile.NewOptions"/>. It reaches
    /// every record the scenario data holds, the kinds of each polymorphic record included, from <see cref="ScenarioData"/>,
    /// and reads a file it lists as a <see cref="ListedFileData"/>.
    /// </summary>
    [JsonSerializable(typeof(ScenarioData))]
    [JsonSerializable(typeof(ListedFileData))]
    private sealed partial class ScenarioJson : JsonSerializerContext;
}
