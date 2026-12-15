namespace WebPoker.DepositRequest;

public record DepositRequest(int BankCardId, decimal Amount, string Cvv);
public record ConfirmRequest(Guid TransactionId, string Code);
