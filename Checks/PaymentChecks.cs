using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebPoker.Controllers;
using WebPoker.DataBaseContext;
using WebPoker.DepositRequest;
using WebPoker.DomainModels;
using WebPoker.Models;
using WebPoker.PaymentServices;

static class PaymentChecks
{
    private static void Check(bool condition)
    {
        if (!condition) throw new Exception("Payment check failed.");
    }

    public static async Task RunAsync()
    {
        var env = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development", Args = []
        }).Environment;
        var spy = new TestPayment();
        var api = new PaymentController(spy, env)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        var request = new DepositRequest(1, 50, "012");
        Check(await api.Deposit(request) is UnauthorizedResult);
        api.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "25")], "test"));
        var result = (OkObjectResult)await api.Deposit(request);
        Check(spy.Owner == 25 && !JsonSerializer.Serialize(result.Value).Contains("012345"));
        spy.Owner = 0;
        Check(await api.Confirm(new ConfirmRequest(Guid.NewGuid(), "012345")) is OkObjectResult);
        Check(spy.Owner == 25);
        Console.WriteLine("Payment claim and response checks passed.");

        // Opt in only on a disposable SQL Server instance with create-database permission.
        var server = Environment.GetEnvironmentVariable("WEBPOKER_TEST_SERVER");
        if (string.IsNullOrWhiteSpace(server)) return;
        var suffix = Guid.NewGuid().ToString("N");
        foreach (var key in new[] { "WEBPOKER_SQL", "WEBPOKER_BANK_SQL" })
            Environment.SetEnvironmentVariable(key,
                new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
                {
                    DataSource = server, InitialCatalog = $"{key}_{suffix}",
                    IntegratedSecurity = true, TrustServerCertificate = true
                }.ConnectionString);

        await using var bank = new BankDbContext();
        await using var poker = new PokerDbContext();
        try
        {
            await poker.Database.MigrateAsync();
            await bank.Database.MigrateAsync();
            var player = new Player { Balance = 100 };
            var card = new BankCard { CardNumber = "TEST-1", CVV = "012", Balance = 80, ExpiresOn = new DateOnly(2099, 1, 1) };
            poker.Players.Add(player);
            bank.Cards.Add(card);
            await poker.SaveChangesAsync();
            await bank.SaveChangesAsync();
            var service = new CardPayment(bank, poker);
            var pending = await service.PayAsync(player.Id, card.Id, 50, "012");
            var code = pending.ConfirmationCode;
            async Task Reject(int owner, string input)
            {
                try { await service.ConfirmPaymentAsync(owner, pending.TransactionId, input); }
                catch (PaymentException) { return; }
                throw new Exception("Unexpected successful payment.");
            }
            await Reject(player.Id + 1, code);
            await Reject(player.Id, code == "000000" ? "000001" : "000000");
            player.AccountStatus = AccountStatus.Blocked;
            await poker.SaveChangesAsync();
            await Reject(player.Id, code);
            Check((await bank.Cards.AsNoTracking().SingleAsync()).Balance == 80);
            player.AccountStatus = AccountStatus.Active;
            await poker.SaveChangesAsync();
            await service.ConfirmPaymentAsync(player.Id, pending.TransactionId, code);
            await Reject(player.Id, code);
            Check((await bank.Cards.AsNoTracking().SingleAsync()).Balance == 30);
            Check((await poker.Players.AsNoTracking().SingleAsync()).Balance == 150);
            Console.WriteLine("SQL payment checks passed.");
        }
        finally
        {
            await bank.Database.EnsureDeletedAsync();
            await poker.Database.EnsureDeletedAsync();
        }
    }

    private sealed class TestPayment : PaymentMethod
    {
        public int Owner { get; set; }
        public override Task<Transaction> PayAsync(int playerId, int bankCardId, decimal amount, string cvv)
        {
            Owner = playerId;
            return Task.FromResult(new Transaction { ConfirmationCode = "012345" });
        }
        public override Task<Transaction> ConfirmPaymentAsync(int playerId, Guid transactionId, string code)
        {
            Owner = playerId;
            return Task.FromResult(new Transaction { Status = TransactionStatus.Completed });
        }
    }
}
