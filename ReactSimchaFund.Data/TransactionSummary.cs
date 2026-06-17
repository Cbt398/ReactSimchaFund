namespace ReactSimchaFund.Data;

public class TransactionSummary
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; }
    public string SimchaName { get; set; }
}
