using System.Collections;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// A run's beliefs as they stand, one <see cref="FactionBeliefs"/> for each faction, in the scenario's faction order. They are
/// immutable, so a faction that learns something gets others.
/// </summary>
/// <param name="work">Counts the times a faction's beliefs are made anew.</param>
internal sealed class BeliefList(IEnumerable<FactionBeliefs> beliefs, WorkCounter work) : IReadOnlyList<FactionBeliefs>
{
    private readonly FactionBeliefs[] _beliefs = [.. beliefs];
    private FactionBeliefs[]? _asTheyStand;

    public int Count => _beliefs.Length;

    public FactionBeliefs this[int index]
    {
        get => _beliefs[index];
        private set
        {
            work.RevisedBeliefs();
            _beliefs[index] = value;
            _asTheyStand = null;
        }
    }

    /// <summary>The beliefs as they stand now, which stay so whatever a faction learns later.</summary>
    public IReadOnlyList<FactionBeliefs> AsTheyStand => _asTheyStand ??= [.. _beliefs];

    /// <summary>
    /// Replaces what <paramref name="faction"/> believes with what it believes after <paramref name="learn"/>.
    /// </summary>
    /// <exception cref="KeyNotFoundException">There are no beliefs for a faction with this id.</exception>
    public void Teach(string faction, Func<FactionBeliefs, FactionBeliefs> learn)
    {
        int i = this.IndexOf(faction);
        this[i] = learn(this[i]);
    }

    /// <summary>
    /// Teaches each faction its sightings of a day, all at once: <paramref name="ofCompanies"/>, then <paramref name="ofArmies"/>.
    /// </summary>
    /// <param name="newsAgainAfterDays">
    /// How many days unseen make a company that hasn't moved news again (<see cref="Scenarios.SightingNews.NewsAgainAfterDays"/>).
    /// </param>
    /// <returns>
    /// Those that are news to their faction (<see cref="FactionBeliefs.Learner.Learn(Sighting, int)"/>), only the first that day of the
    /// same company or army, each list in its order.
    /// </returns>
    public (List<Sighting> OfCompanies, List<ArmySighting> OfArmies) Learn(
        List<Sighting> ofCompanies, List<ArmySighting> ofArmies, int newsAgainAfterDays)
    {
        var learners = new FactionBeliefs.Learner?[_beliefs.Length];
        var news = (OfCompanies: new List<Sighting>(), OfArmies: new List<ArmySighting>());
        foreach (var sighting in ofCompanies)
        {
            if (LearnerOf(sighting.Faction).Learn(sighting, newsAgainAfterDays))
            {
                news.OfCompanies.Add(sighting);
            }
        }

        foreach (var sighting in ofArmies)
        {
            if (LearnerOf(sighting.Faction).Learn(sighting))
            {
                news.OfArmies.Add(sighting);
            }
        }

        for (int i = 0; i < learners.Length; i++)
        {
            if (learners[i] is { } learner)
            {
                this[i] = learner.Learned();
            }
        }

        return news;

        FactionBeliefs.Learner LearnerOf(string faction)
        {
            int i = this.IndexOf(faction);
            return learners[i] ??= new FactionBeliefs.Learner(_beliefs[i]);
        }
    }

    public IEnumerator<FactionBeliefs> GetEnumerator() => _beliefs.AsEnumerable().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
