namespace LotrTactics.Core.Chronicles;

/// <summary>The names of the slots chronicle templates can use.</summary>
public static class ChronicleSlots
{
    /// <summary>The date of the tick the event happened on, as the scenario's calendar writes it.</summary>
    public const string Date = "date";

    /// <summary>The name of the company the event happened to.</summary>
    public const string Company = "company";

    /// <summary>The name of the army the event happened to.</summary>
    public const string Army = "army";

    /// <summary>The name of the character the event happened to.</summary>
    public const string Character = "character";

    /// <summary>The name of the place the event happened at.</summary>
    public const string Place = "place";

    /// <summary>The name of the faction the event is about, such as the one a place passed to.</summary>
    public const string Faction = "faction";

    /// <summary>The name of the place a company or army set out from.</summary>
    public const string From = "from";

    /// <summary>The name of the place a company or army set out for.</summary>
    public const string To = "to";

    /// <summary>The name of the company or army that made a sighting.</summary>
    public const string Searcher = "searcher";

    /// <summary>How many troops an army was seen with, as a whole number.</summary>
    public const string Strength = "strength";

    /// <summary>The name of the item the event happened to.</summary>
    public const string Item = "item";

    /// <summary>The name of the character who holds the item the event happened to.</summary>
    public const string Holder = "holder";

    /// <summary>The name of the character who dominated the character the event happened to.</summary>
    public const string Dominator = "dominator";

    /// <summary>The name of the anchor the event belongs to.</summary>
    public const string Anchor = "anchor";

    /// <summary>
    /// The name of the character or item the event is about, where it can be either, or of the company or army that met an
    /// incident.
    /// </summary>
    public const string Subject = "subject";

    /// <summary>The name of the side the event is about, such as the first of two sides that became hostile.</summary>
    public const string Side = "side";

    /// <summary>The name of the other side the event is about, such as the second of two sides that made peace.</summary>
    public const string OtherSide = "otherSide";

    /// <summary>How many days the event lasted, such as the rounds of a battle.</summary>
    public const string Days = "days";

    /// <summary>
    /// How many troops <paramref name="side"/>'s armies lost in a battle: <c>losses:</c> and the side's id, such as
    /// <c>losses:west</c>, one slot for each declared side.
    /// </summary>
    public static string LossesOf(Factions.Side side) => $"losses:{side.Id}";
}
