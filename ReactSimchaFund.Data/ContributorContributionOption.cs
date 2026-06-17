namespace ReactSimchaFund.Data;

public class ContributorContributionOption
{
    public int ContributorId { get; set; }
    public string Name { get; set; }
    public string PhoneNumber { get; set; }
    public decimal Balance { get; set; }
    public bool Selected { get; set; }
    public decimal Amount { get; set; }
}
