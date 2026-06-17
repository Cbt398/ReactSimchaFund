namespace ReactSimchaFund.Data;

public class ContributorsRepository
{
    private readonly string _connectionString;

    public ContributorsRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public List<ContributorSummary> GetContributors()
    {
        using var context = new SimchaFundDataContext(_connectionString);

        var balances = GetBalances(context);

        return context.Contributors
            .OrderBy(c => c.Name)
            .ToList()
            .Select(c => new ContributorSummary
            {
                Id = c.Id,
                Name = c.Name,
                PhoneNumber = c.PhoneNumber,
                Notes = c.Notes,
                Balance = balances.FirstOrDefault(b => b.ContributorId == c.Id)?.Balance ?? 0
            })
            .ToList();
    }

    public ContributorDetails GetContributorDetails(int id)
    {
        using var context = new SimchaFundDataContext(_connectionString);

        var contributor = context.Contributors.FirstOrDefault(c => c.Id == id);
        if (contributor == null)
        {
            return null;
        }

        var deposits = context.Deposits
            .Where(d => d.ContributorId == id)
            .ToList();

        var contributions = context.SimchaContributions
            .Where(c => c.ContributorId == id)
            .ToList();

        var simchaIds = contributions
            .Select(c => c.SimchaId)
            .Distinct()
            .ToList();

        var simchas = context.Simchas
            .Where(s => simchaIds.Contains(s.Id))
            .ToDictionary(s => s.Id, s => s.Name);

        var transactions = deposits.Select(d => new TransactionSummary
            {
                Id = d.Id,
                Date = d.DepositDate,
                Amount = d.Amount,
                Description = d.Description,
                SimchaName = null
            })
            .Concat(contributions.Select(c => new TransactionSummary
            {
                Id = c.Id * -1,
                Date = c.ContributionDate,
                Amount = c.Amount * -1,
                Description = "Simcha contribution",
                SimchaName = simchas.ContainsKey(c.SimchaId) ? simchas[c.SimchaId] : null
            }))
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToList();

        return new ContributorDetails
        {
            Id = contributor.Id,
            Name = contributor.Name,
            PhoneNumber = contributor.PhoneNumber,
            Notes = contributor.Notes,
            Balance = transactions.Sum(t => t.Amount),
            Transactions = transactions
        };
    }

    public void AddContributor(string name, string phoneNumber, string notes, decimal openingDeposit)
    {
        using var context = new SimchaFundDataContext(_connectionString);

        var contributor = new Contributor
        {
            Name = name,
            PhoneNumber = phoneNumber,
            Notes = notes,
            CreatedAt = DateTime.Now
        };

        context.Contributors.Add(contributor);
        context.SaveChanges();

        if (openingDeposit > 0)
        {
            AddDeposit(context, contributor.Id, openingDeposit, "Opening deposit");
        }
    }

    public void AddDeposit(int contributorId, decimal amount, string description)
    {
        using var context = new SimchaFundDataContext(_connectionString);
        AddDeposit(context, contributorId, amount, string.IsNullOrWhiteSpace(description) ? "Deposit" : description);
    }

    private void AddDeposit(SimchaFundDataContext context, int contributorId, decimal amount, string description)
    {
        context.Deposits.Add(new Deposit
        {
            ContributorId = contributorId,
            Amount = amount,
            Description = description,
            DepositDate = DateTime.Now
        });

        context.SaveChanges();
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

public class ContributorBalance
{
    public int ContributorId { get; set; }
    public decimal Balance { get; set; }
}
