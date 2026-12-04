namespace LotrTactics.Core.Runs;

/// <summary>
/// The armies in a run that are led now, and the companies that march with them, as <see cref="ArmyLeaders"/> says. Who leads
/// an army follows from who travels with whom, the armies and their leaders, and the characters' states and sides, so it is
/// only worked out again once one of them has changed.
/// </summary>
/// <param name="work">Counts each marching company looked at to see where it stands.</param>
internal sealed class LedArmies(ArmyList armies, CompanyList companies, CharacterStates states, WorkCounter work)
{
    /// <summary>The armies that are led, in their order, and the company that marches with each, all by their indexes.</summary>
    private readonly List<(int Army, int Company)> _led = [];
    private bool _areAllWithLeaders;
    private (int Members, int Leaders, int States)? _asOf;

    /// <summary>Whether every army that has a leader is led by them now.</summary>
    public bool AreAllWithLeaders
    {
        get
        {
            MakeSure();
            return _areAllWithLeaders;
        }
    }

    /// <summary>
    /// Whether the company with the index <paramref name="company"/> marches with an army, its leader travelling in it, and so
    /// makes no way of its own.
    /// </summary>
    public bool HasMarching(int company)
    {
        MakeSure();
        foreach (var led in _led)
        {
            if (led.Company == company)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Puts the company of every army's leader where the army stands now.</summary>
    public void Follow()
    {
        MakeSure();
        foreach (var (army, company) in _led)
        {
            work.LookedAtOne();
            if (companies[company].Position != armies[army].PositionInTravelDays())
            {
                ArmyLeaders.BringTo(armies[army], companies, states);
            }
        }
    }

    private void MakeSure()
    {
        var now = (companies.MemberChanges, armies.ArmyOrLeaderChanges, states.Version);
        if (_asOf == now)
        {
            return;
        }

        _led.Clear();
        _areAllWithLeaders = true;
        for (int army = 0; army < armies.Count; army++)
        {
            if (armies[army].Leader is null)
            {
                continue;
            }

            int company = ArmyLeaders.IndexOfCompanyLeading(armies[army], armies, companies, states);
            if (company >= 0)
            {
                _led.Add((army, company));
            }

            _areAllWithLeaders &= company >= 0;
        }

        _asOf = now;
    }
}
