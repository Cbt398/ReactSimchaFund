namespace ReactSimchaFund.Data;

public class SimchasRepository
{
    private readonly string _connectionString;

    public SimchasRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public List<SimchaSummary> GetSimchas()
    {
        using var context = new SimchaFundDataContext(_connectionString);

        var contributions = context.SimchaContributions
            .GroupBy(c => c.SimchaId)
            .Select(g => new
            {
                SimchaId = g.Key,
                Count = g.Count(),
                Total = g.Sum(c => c.Amount)
            })
            .ToList();

        return context.Simchas
            .OrderByDescending(s => s.SimchaDate)
            .ToList()
            .Select(s =>
            {
                var contribution = contributions.FirstOrDefault(c => c.SimchaId == s.Id);
                return new SimchaSummary
                {
                    Id = s.Id,
                    Name = s.Name,
                    SimchaDate = s.SimchaDate,
                    GiftDescription = s.GiftDescription,
                    TotalGiftCost = s.TotalGiftCost,
                    ContributorCount = contribution?.Count ?? 0,
                    TotalContributed = contribution?.Total ?? 0
                };
            })
            .ToList();
    }

    public void AddSimcha(string name, DateTime simchaDate, string giftDescription, decimal totalGiftCost)
    {
        using var context = new SimchaFundDataContext(_connectionString);

        context.Simchas.Add(new Simcha
        {
            Name = name,
            SimchaDate = simchaDate,
            GiftDescription = giftDescription,
            TotalGiftCost = totalGiftCost,
            CreatedAt = DateTime.Now
        });

        context.SaveChanges();
    }

    public SimchaContributionSetup GetContributionSetup(int simchaId)
    {
        using var context = new SimchaFundDataContext(_connectionString);

        var simcha = context.Simchas.FirstOrDefault(s => s.Id == simchaId);
        if (simcha == null)
        {
            return null;
        }

        var balances = GetBalances(context);

        var existingContributions = context.SimchaContributions
            .Where(c => c.SimchaId == simchaId)
            .ToList();

        return new SimchaContributionSetup
        {
            Simcha = new SimchaSummary
            {
                Id = simcha.Id,
                Name = simcha.Name,
                SimchaDate = simcha.SimchaDate,
                GiftDescription = simcha.GiftDescription,
                TotalGiftCost = simcha.TotalGiftCost,
                ContributorCount = existingContributions.Count,
                TotalContributed = existingContributions.Sum(c => c.Amount)
            },
            Contributors = context.Contributors
                .OrderBy(c => c.Name)
                .ToList()
                .Select(c =>
                {
                    var contribution = existingContributions.FirstOrDefault(sc => sc.ContributorId == c.Id);
                    return new ContributorContributionOption
                    {
                        ContributorId = c.Id,
                        Name = c.Name,
                        PhoneNumber = c.PhoneNumber,
                        Balance = balances.FirstOrDefault(b => b.ContributorId == c.Id)?.Balance ?? 0,
                        Selected = contribution != null,
                        Amount = contribution?.Amount ?? 0
                    };
                })
                .ToList()
        };
    }

    public string SaveContributions(int simchaId, List<ContributionInput> contributions)
    {
        using var context = new SimchaFundDataContext(_connectionString);

        var simcha = context.Simchas.FirstOrDefault(s => s.Id == simchaId);
        if (simcha == null)
        {
            return "Simcha not found.";
        }

        var cleanContributions = contributions
            .Where(c => c.Amount > 0)
            .GroupBy(c => c.ContributorId)
            .Select(g => new ContributionInput
            {
                ContributorId = g.Key,
                Amount = g.Sum(c => c.Amount)
            })
            .ToList();

        var previousContributions = context.SimchaContributions
            .Where(c => c.SimchaId == simchaId)
            .ToList();

        context.SimchaContributions.RemoveRange(previousContributions);
        context.SaveChanges();

        var balances = GetBalances(context);

        foreach (var contribution in cleanContributions)
        {
            var balance = balances.FirstOrDefault(b => b.ContributorId == contribution.ContributorId)?.Balance ?? 0;
            if (contribution.Amount > balance)
            {
                return $"A contribution is larger than the available balance.";
            }
        }

        foreach (var contribution in cleanContributions)
        {
            context.SimchaContributions.Add(new SimchaContribution
            {
                SimchaId = simchaId,
                ContributorId = contribution.ContributorId,
                Amount = contribution.Amount,
                ContributionDate = DateTime.Now
            });
        }

        context.SaveChanges();
        return null;
    }

    /// <summary>
    /// Adds or updates ONE contributor's contribution to a simcha without touching other contributors.
    /// Used by the AI message parser so it never wipes existing contributions.
    /// Returns an error string on failure, null on success.
    /// </summary>
    public string AddOrUpdateSingleContribution(int simchaId, int contributorId, decimal amount)
    {
        using var context = new SimchaFundDataContext(_connectionString);

        var simcha = context.Simchas.FirstOrDefault(s => s.Id == simchaId);
        if (simcha == null) return "Simcha not found.";

        if (amount <= 0) return "Amount must be greater than zero.";

        // Get the contributor's balance EXCLUDING any prior contribution to this simcha
        // (so they can change their amount without being double-charged)
        var priorForThisSimcha = context.SimchaContributions
            .Where(c => c.SimchaId == simchaId && c.ContributorId == contributorId)
            .Sum(c => (decimal?)c.Amount) ?? 0;

        var balances = GetBalances(context);
        var currentBalance = (balances.FirstOrDefault(b => b.ContributorId == contributorId)?.Balance ?? 0)
                             + priorForThisSimcha; // add back prior so we're checking net new spend

        if (amount > currentBalance)
            return $"Insufficient balance. Available: ${currentBalance:F2}, requested: ${amount:F2}.";

        // Remove only this contributor's prior entry for this simcha (if any)
        var existing = context.SimchaContributions
            .Where(c => c.SimchaId == simchaId && c.ContributorId == contributorId)
            .ToList();
        context.SimchaContributions.RemoveRange(existing);

        context.SimchaContributions.Add(new SimchaContribution
        {
            SimchaId = simchaId,
            ContributorId = contributorId,
            Amount = amount,
            ContributionDate = DateTime.Now
        });

        context.SaveChanges();
        return null;
    }

    private List<ContributorBalance> GetBalances(SimchaFundDataContext context)
    {
        var deposits = context.Deposits
            .GroupBy(d => d.ContributorId)
            .Select(g => new { ContributorId = g.Key, TotalDeposits = g.Sum(d => d.Amount) })
            .ToList();

        var contributions = context.SimchaContributions
            .GroupBy(c => c.ContributorId)
            .Select(g => new { ContributorId = g.Key, TotalContributions = g.Sum(c => c.Amount) })
            .ToList();

        return context.Contributors
            .Select(c => c.Id)
            .ToList()
            .Select(id => new ContributorBalance
            {
                ContributorId = id,
                Balance = (deposits.FirstOrDefault(d => d.ContributorId == id)?.TotalDeposits ?? 0)
                    - (contributions.FirstOrDefault(c => c.ContributorId == id)?.TotalContributions ?? 0)
            })
            .ToList();
    }
}
