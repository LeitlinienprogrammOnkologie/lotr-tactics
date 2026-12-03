using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>Something a company did on the move.</summary>
internal abstract record Movement(Company Company);

/// <summary><see cref="Movement.Company"/> set out from <paramref name="From"/> along a route to <paramref name="To"/>.</summary>
internal sealed record Departure(Company Company, string From, string To) : Movement(Company);

/// <summary><see cref="Movement.Company"/> arrived at <paramref name="Place"/> at the end of a route.</summary>
internal sealed record Arrival(Company Company, string Place) : Movement(Company);

/// <summary>
/// Moves companies along routes. A company has one day of travel to spend each tick. On a route it keeps going until
/// it arrives; at a place it decides what to do, and if it sets out, spends what is left of the day on the new route.
/// </summary>
internal static class Travel
{
    public const decimal DaysPerTick = 1m;

    /// <summary>
    /// Moves <paramref name="company"/> through one tick, adding what it did to <paramref name="movements"/>. It decides
    /// at places with what <paramref name="context"/> lets it know. Each time it stands at a place about to decide, at
    /// the start of the day or on coming to a place with time left to travel on, <paramref name="atPlace"/> first lets
    /// the run act on it being there, as an anchor that needs it there does.
    /// </summary>
    /// <param name="atPlace">
    /// Given the company as it stands at a place, returns it as it stands once the run has acted, perhaps with members
    /// joined or gone, or null if it is gone altogether.
    /// </param>
    /// <param name="settingOut">
    /// Given the company as it is about to set out from a place, returns it as it sets out: without those who stay where
    /// they are, the dominated, whom the run leaves behind (<see cref="CharacterStates.LeaveDominatedBehind"/>). It always
    /// keeps those who act.
    /// </param>
    /// <param name="delay">The part of the day the company has lost, such as to an incident, and does not travel.</param>
    /// <returns>The company where it stands at the end of the tick, or null if it is gone.</returns>
    public static Company? OneTick(
        Company company,
        DecisionContext context,
        List<Movement> movements,
        Func<Company, Company?> atPlace,
        Func<Company, Company> settingOut,
        decimal delay = 0)
    {
        var scenario = context.Scenario;
        decimal left = DaysPerTick - delay;
        while (left > 0)
        {
            if (company.Position is AtPlace)
            {
                if (atPlace(company) is not { } there)
                {
                    return null;
                }

                company = there;
            }

            if (!AnyActs(company, context))
            {
                return company; // with no one to act, a company stops where it is, even part way along a route
            }

            if (company.Position is AtPlace at)
            {
                if (CompanyDecisions.Choose(company, at.Place, context) is not { } route)
                {
                    break;
                }

                company = settingOut(company) with { Position = new OnRoute(route.Id, at.Place, route.OtherEnd(at.Place), 0) };
                movements.Add(new Departure(company, at.Place, route.OtherEnd(at.Place)));
            }

            var on = (OnRoute)company.Position;
            decimal remaining = scenario.Map.Route(on.Route).TravelDays - on.DaysTravelled;
            if (left < remaining)
            {
                company = company with { Position = on with { DaysTravelled = on.DaysTravelled + left } };
                break;
            }

            left -= remaining;
            company = company with { Position = new AtPlace(on.To) };
            movements.Add(new Arrival(company, on.To));
        }

        return company;
    }

    private static bool AnyActs(Company company, DecisionContext context)
    {
        for (int i = 0; i < company.Members.Count; i++)
        {
            if (context.Acts(company.Members[i]))
            {
                return true;
            }
        }

        return false;
    }
}
