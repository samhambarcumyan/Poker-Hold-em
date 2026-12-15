namespace WebPoker.DomainModels;

public class Transaction
{
    public Guid TransactionId { get; set; } = Guid.NewGuid();
    public int? PlayerId { get; set; }
    public int BankCardId { get; set; }
    public decimal AmountAmd { get; set; }
    public TransactionStatus Status { get; set; } = TransactionStatus.Pending;

    [System.ComponentModel.DataAnnotations.MaxLength(6)]
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ConfirmationCode { get; set; }
    public DateTimeOffset? CodeExpiresAt { get; set; }
}