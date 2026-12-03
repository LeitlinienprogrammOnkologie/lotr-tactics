namespace LotrTactics.Core.Scenarios;

/// <summary>
/// A scenario in a folder (design §2, spec "Scenarios in folders"): the scenario file, such as
/// <c>data/scenarios/war-of-the-ring/scenario.json</c>, lists the scenario's other files in order, since a browser can't
/// list a folder:
/// <code>
/// "files": [ "factions.json", "characters/hobbits.json", "anchors/the-road.json" ]   // optional, relative to the scenario file
/// </code>
/// A listed file is an object with any of these lists, each written as it is in the scenario file, so that a people's
/// companies can stand beside its characters, or the places it owns beside its armies:
/// <code>
/// {
///   "arc": "...",         // needed with "anchors": the arc they belong to, as it is named to people
///   "factions": [ ... ], "characters": [ ... ], "companies": [ ... ], "items": [ ... ],
///   "places": [ ... ], "armies": [ ... ], "anchors": [ ... ]
/// }
/// </code>
/// Everything else, such as the sides, the templates and the settings, stays in the scenario file. The files are read as one
/// scenario: each list is the scenario file's own, if it has one, and then each listed file's in the order listed, and
/// everything in one file may refer to anything in another. An error in a listed file names it, and the place in that file.
/// </summary>
public static partial class ScenarioFile
{
    /// <summary><paramref name="data"/> with its lists holding what the files it lists hold too.</summary>
    /// <param name="name">The scenario file, which the listed files are relative to.</param>
    private static ScenarioData WithListedFiles(string name, ScenarioData data, Func<string, string?> read)
    {
        var parts = new List<(string InFile, ListedFileData Data)>
        {
            ("", new ListedFileData(null, data.Factions, data.Characters, data.Companies, data.Items, data.Places, data.Armies, data.Anchors)),
        };
        var files = data.Files ?? [];
        var listedAt = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < files.Count; i++)
        {
            string file = files[i];
            string path = Resolve(name, file);
            if (!listedAt.TryAdd(path, i))
            {
                throw new FormatException($"files[{i}] names '{file}', which files[{listedAt[path]}] names already.");
            }

            var part = DataFile.Parse(path, DataFile.Text(read, path, "scenario"), "scenario", Context.ListedFileData);
            string inFile = $"{file}: ";
            if (part.Anchors is not null && string.IsNullOrWhiteSpace(part.Arc))
            {
                throw new FormatException($"{inFile}arc is needed, because the file has anchors.");
            }

            parts.Add((inFile, part));
        }

        return data with
        {
            Factions = Merged("factions", p => p.Factions),
            Characters = Merged("characters", p => p.Characters),
            Companies = Merged("companies", p => p.Companies),
            Items = Merged("items", p => p.Items),
            Places = Merged("places", p => p.Places),
            Armies = Merged("armies", p => p.Armies),
            Anchors = Merged("anchors", p => p.Anchors),
        };

        ScenarioList<T> Merged<T>(string list, Func<ListedFileData, IReadOnlyList<T>?> of)
        {
            var merged = new ScenarioList<T>();
            foreach (var (inFile, part) in parts)
            {
                merged.AddFrom(inFile, part.Arc, list, of(part) ?? []);
            }

            return merged;
        }
    }

    /// <summary>
    /// One of the lists a scenario's files may each hold a part of, such as its characters, which knows where each element
    /// is written, for the errors that name it.
    /// </summary>
    private sealed class ScenarioList<T> : List<T>
    {
        private readonly List<Origin> _origins = [];

        /// <summary>
        /// Where the element at <paramref name="index"/> is written, such as "characters[3]", or in a listed file,
        /// "characters/hobbits.json: characters[3]", with its index in that file.
        /// </summary>
        public string WhereIs(int index) => _origins[index].InFile + _origins[index].Where;

        /// <summary>What an error that names the element at <paramref name="index"/> some other way starts with: its listed file, or nothing.</summary>
        public string InFile(int index) => _origins[index].InFile;

        /// <summary>The arc the file of the element at <paramref name="index"/> names, or null if it names none.</summary>
        public string? ArcOf(int index) => _origins[index].Arc;

        /// <summary>What this list's elements were read or made into, in order, each written where its own is.</summary>
        public ScenarioList<TMade> As<TMade>(IEnumerable<TMade> made)
        {
            var list = new ScenarioList<TMade>();
            list.AddRange(made);
            list._origins.AddRange(_origins);
            return list;
        }

        /// <summary>Adds <paramref name="elements"/>, the list <paramref name="name"/> of a file.</summary>
        /// <param name="inFile">What comes before a place in that file, such as "characters/hobbits.json: ", or nothing for the scenario file.</param>
        public void AddFrom(string inFile, string? arc, string name, IReadOnlyList<T> elements)
        {
            AddRange(elements);
            _origins.AddRange(elements.Select((_, i) => new Origin(inFile, $"{name}[{i}]", arc)));
        }
    }

    /// <param name="InFile">What comes before a place in its file, or nothing in the scenario file.</param>
    /// <param name="Where">Its place there, such as "characters[3]".</param>
    /// <param name="Arc">The arc its file names, if any.</param>
    private sealed record Origin(string InFile, string Where, string? Arc);

    /// <summary>The ids read so far that must differ from one another, each with where it is written, which may be in another file.</summary>
    private sealed class SeenIds
    {
        private readonly Dictionary<string, string> _where = new(StringComparer.Ordinal);

        /// <summary>Adds the id of the thing at <paramref name="where"/>.</summary>
        /// <exception cref="FormatException">It is missing, or something has it already, which the message names too.</exception>
        public void Add(string id, string where)
        {
            if (UniqueIds.Problem(id, where, seen => _where.TryAdd(seen, where)) is { } problem)
            {
                throw new FormatException(_where.TryGetValue(id, out string? first) ? $"{problem} {first} has it already." : problem);
            }
        }

        /// <summary>Adds the id <paramref name="idOf"/> gives each of <paramref name="list"/>.</summary>
        public void AddAll<T>(ScenarioList<T> list, Func<T, string> idOf)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Add(idOf(list[i]), list.WhereIs(i));
            }
        }
    }

    private sealed record ListedFileData(
        string? Arc = null,
        IReadOnlyList<FactionData>? Factions = null,
        IReadOnlyList<CharacterData>? Characters = null,
        IReadOnlyList<CompanyData>? Companies = null,
        IReadOnlyList<ItemData>? Items = null,
        IReadOnlyList<PlaceData>? Places = null,
        IReadOnlyList<ArmyData>? Armies = null,
        IReadOnlyList<AnchorData>? Anchors = null);
}
