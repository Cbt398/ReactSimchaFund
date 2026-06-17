namespace ReactSimchaFund.Data;

public class ContributorDetails : ContributorSummary
{
    public List<TransactionSummary> Transactions { get; set; }
}
