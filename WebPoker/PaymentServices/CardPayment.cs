using Microsoft.Data.SqlClient;
using WebPoker.Models;
using Microsoft.EntityFrameworkCore;
using WebPoker.DataBaseContext;
using WebPoker.DomainModels;
namespace WebPoker.PaymentServices;

public class CardPayment : PaymentMethod
{
    private readonly BankDbContext _context;

    private readonly PokerDbContext _poker;

    public CardPayment(BankDbContext context, PokerDbContext poker)
    {
        _context = context;
        _poker = poker;
    }

    public override async Task<Transaction> PayAsync(
        int playerId,
        int bankCardId,
        decimal amount,
        string cvv)
    {
        if (amount <= 0 || amount > 100_000_000m || decimal.Truncate(amount) != amount)
            throw new PaymentException("Enter a whole amount between 1 and 100000000.");
        if (cvv is not { Length: 3 } || !cvv.All(char.IsAsciiDigit))
            throw new PaymentException("Invalid test card.");

        if (playerId <= 0 || !await _poker.Players.AnyAsync(p =>
                p.Id == playerId && p.AccountStatus != AccountStatus.Blocked))
            throw new PaymentException("Player unavailable.");

        var card = await _context.Cards.AsNoTracking().SingleOrDefaultAsync(c => c.Id == bankCardId);
        if (card is null || !card.CardNumber.StartsWith("TEST-", StringComparison.Ordinal)
            || card.CVV != cvv || card.ExpiresOn < DateOnly.FromDateTime(DateTime.Now))
            throw new PaymentException("Invalid test card.");
        if (card.Balance < amount)
            throw new PaymentException("Insufficient balance.");

        var transaction = new Transaction()
        {
            PlayerId = playerId,
            BankCardId = bankCardId,
            AmountAmd = amount,
            Status = TransactionStatus.Pending,
            ConfirmationCode = System.Security.Cryptography.RandomNumberGenerator.GetInt32(1_000_000).ToString("D6"),
            CodeExpiresAt = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        await _context.Transactions.AddAsync(transaction);
        await _context.SaveChangesAsync();

        return transaction;

    }

    public override async Task<Transaction> ConfirmPaymentAsync(int playerId, Guid transactionId, string code)
    {
        if (playerId <= 0 || code is not { Length: 6 } || !code.All(char.IsAsciiDigit))
            throw new PaymentException("Enter a six-digit code.");

        await using var dbTransaction = await _context.Database.BeginTransactionAsync();

        // Only one request can change this payment from Pending to Completed.
        var confirmed = await _context.Transactions
            .Where(t => t.PlayerId == playerId && t.TransactionId == transactionId
                && t.Status == TransactionStatus.Pending
                && t.ConfirmationCode == code && t.CodeExpiresAt > DateTimeOffset.UtcNow
                && t.AmountAmd > 0)
            .ExecuteUpdateAsync(update => update
                .SetProperty(t => t.Status, TransactionStatus.Completed)
                .SetProperty(t => t.ConfirmationCode, (string?)null)
                .SetProperty(t => t.CodeExpiresAt, (DateTimeOffset?)null));

        if (confirmed != 1)
            throw new PaymentException("Invalid or expired code, or payment is no longer pending.");

        var payment = await _context.Transactions.AsNoTracking()
            .SingleAsync(t => t.TransactionId == transactionId);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var debited = await _context.Cards
            .Where(c => c.Id == payment.BankCardId && c.ExpiresOn >= today
                && c.Balance >= payment.AmountAmd)
            .ExecuteUpdateAsync(update => update
                .SetProperty(c => c.Balance, c => c.Balance - payment.AmountAmd));

        if (debited != 1)
            throw new PaymentException("Card unavailable, expired or insufficient balance.");

        // Both databases must share a SQL Server instance and this transaction's connection.
        var bank = _context.Database.GetDbConnection();
        var poker = _poker.Database.GetDbConnection();
        if (!string.Equals(bank.DataSource, poker.DataSource, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(poker.Database))
            throw new InvalidOperationException("Configure both databases on the same SQL Server.");

        using var sql = new SqlCommandBuilder();
        var database = sql.QuoteIdentifier(poker.Database).Replace("{", "{{").Replace("}", "}}");
        // Only the quoted database identifier is dynamic. Values use SQL parameters.
        var creditSql = $"UPDATE {database}.[dbo].[Players] SET [Balance] = [Balance] + @chips " +
            "WHERE [Id] = @player AND [AccountStatus] <> @blocked";
        var credited = await _context.Database.ExecuteSqlRawAsync(creditSql,
            new SqlParameter("@chips", payment.AmountAmd),
            new SqlParameter("@player", playerId),
            new SqlParameter("@blocked", (int)AccountStatus.Blocked));
        if (credited != 1)
            throw new PaymentException("Player unavailable.");

        await dbTransaction.CommitAsync();
        return payment;
    }
}
