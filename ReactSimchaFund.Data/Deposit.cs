namespace ReactSimchaFund.Data;

public class Deposit
{
    public int Id { get; set; }
    public int ContributorId { get; set; }
    public DateTime DepositDate { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; }
}
