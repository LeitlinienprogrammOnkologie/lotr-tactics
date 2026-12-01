using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Places changing owner (design §5, §9, spec "Battles"). A scenario with armies, or with an anchor that adds one, needs
/// the template for it:
/// <code>
/// "templates": {
///   "placeCaptured": "{date}: {army} ... {place} ... {faction}."  // a place passing to {faction}, taken by {army}
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static ScenarioTemplates WithCaptureTemplate(ScenarioTemplates templates, TemplatesData data, bool hasArmies) =>
        templates with
        {
            PlaceCaptured = ArmyTemplate(
                "placeCaptured", data.PlaceCaptured, hasArmies, ChronicleSlots.Date, ChronicleSlots.Place, ChronicleSlots.Faction, ChronicleSlots.Army),
        };
}
