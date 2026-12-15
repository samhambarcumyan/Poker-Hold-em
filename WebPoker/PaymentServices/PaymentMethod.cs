using WebPoker.DomainModels;
namespace WebPoker.PaymentServices;
public abstract class PaymentMethod
{
    public abstract Task<Transaction> PayAsync(
        int playerId,
        int bankCardId,
        decimal amount,
        string cvv);

    public abstract Task<Transaction> ConfirmPaymentAsync(
        int playerId,
        Guid transactionId,
        string code);
}
