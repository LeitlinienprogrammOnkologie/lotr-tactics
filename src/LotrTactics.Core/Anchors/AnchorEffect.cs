namespace LotrTactics.Core.Anchors;

/// <summary>A change an anchor makes to a run when it fires, from the fixed set of design §4.</summary>
public abstract record AnchorEffect;

/// <summary>
/// <paramref name="Character"/> is put at <paramref name="Place"/>, even from the middle of a route. A character who
/// travels with others leaves their company first, as with <see cref="LeaveCompany"/>.
/// </summary>
public sealed record MoveCharacter(string Character, string Place) : AnchorEffect;

/// <summary>
/// <paramref name="Character"/> joins the company <paramref name="CompanyOf"/> is in, wherever it is, and leaves their
/// own. A company that loses its last member is gone.
/// </summary>
public sealed record JoinCompany(string Character, string CompanyOf) : AnchorEffect;

/// <summary>
/// <paramref name="Character"/> leaves their company and travels on alone from where it stands, as a company of one
/// named after them. A character who is already alone stays as they are.
/// </summary>
public sealed record LeaveCompany(string Character) : AnchorEffect;
