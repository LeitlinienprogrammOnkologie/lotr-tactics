using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The anchors' preconditions on armies (spec "Anchors"), checked once the armies are read, since the anchors are read
/// before them: <c>{ "kind": "armyAt", "army": "army-id", "place": "place-id" }</c> must name one of the scenario's
/// armies, or one an anchor adds.
/// </summary>
public static partial class ScenarioFile
{
    private static void CheckArmyPreconditions(ScenarioList<Anchor> anchors, List<Army> armies)
    {
        var fielded = new HashSet<string>(
            [.. armies.Select(a => a.Id), .. anchors.SelectMany(a => a.Effects).OfType<AddArmy>().Select(a => a.Army.Id)],
            StringComparer.Ordinal);
        for (int i = 0; i < anchors.Count; i++)
        {
            for (int n = 0; n < anchors[i].Preconditions.Count; n++)
            {
                if (anchors[i].Preconditions[n] is ArmyAt at && !fielded.Contains(at.Army))
                {
                    throw new FormatException(
                        $"{anchors.WhereIs(i)}.preconditions[{n}].army names '{at.Army}', which is not one of the scenario's armies.");
                }
            }
        }
    }
}
