namespace WebPoker.DomainModels;
public class BankCard
{
    public int Id { get; set; }
    public string CardNumber { get; set; } = string.Empty;
    public DateOnly ExpiresOn { get; set; }
    public decimal Balance { get; set; }
    public string CVV { get; set; } = string.Empty;
}
