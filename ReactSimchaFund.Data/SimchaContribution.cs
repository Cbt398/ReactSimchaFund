namespace ReactSimchaFund.Data;

public class SimchaContribution
{
    public int Id { get; set; }
    public int SimchaId { get; set; }
    public int ContributorId { get; set; }
    public DateTime ContributionDate { get; set; }
    public decimal Amount { get; set; }
}
