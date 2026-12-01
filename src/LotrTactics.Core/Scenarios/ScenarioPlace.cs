namespace LotrTactics.Core.Scenarios;

/// <summary>
/// What a scenario says about one place on its map beyond what the shared map does (design §5, §13): the faction that
/// owns it when a run starts, if any, and its fortifications. A place's garrison is the armies of its owner's side that
/// are at the place, so it is not kept here.
/// </summary>
/// <param name="Place">The id of the place on the scenario's map.</param>
/// <param name="Owner">The id of the faction that owns the place when a run starts, or null if no one does.</param>
/// <param name="Fortifications">How strongly the place is built for defence: 0 for an open place, more for a stronger one.</param>
public sealed record ScenarioPlace(string Place, string? Owner, int Fortifications);
