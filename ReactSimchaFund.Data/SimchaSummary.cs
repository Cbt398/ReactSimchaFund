namespace ReactSimchaFund.Data;

public class SimchaSummary
{
    public int Id { get; set; }
    public string Name { get; set; }
    public DateTime SimchaDate { get; set; }
    public string GiftDescription { get; set; }
    public decimal TotalGiftCost { get; set; }
    public int ContributorCount { get; set; }
    public decimal TotalContributed { get; set; }
}
