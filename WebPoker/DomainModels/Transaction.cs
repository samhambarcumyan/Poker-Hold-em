namespace WebPoker.DomainModels;
public class Transaction
{
    public Guid TransactionId { get; set; }
    public TransactionStatus? Status { get; set; }

}
