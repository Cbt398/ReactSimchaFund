namespace ReactSimchaFund.Data;

public class Simcha
{
    public int Id { get; set; }
    public string Name { get; set; }
    public DateTime SimchaDate { get; set; }
    public string GiftDescription { get; set; }
    public decimal TotalGiftCost { get; set; }
    public DateTime CreatedAt { get; set; }
}
