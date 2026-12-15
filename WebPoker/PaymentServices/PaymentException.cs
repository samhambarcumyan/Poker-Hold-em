namespace WebPoker.PaymentServices;

public sealed class PaymentException(string message) : Exception(message);
