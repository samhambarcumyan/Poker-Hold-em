# WebPoker
Open WebPoker.slnx in Visual Studio with .NET 11 and SQL Server. Set WEBPOKER_SQL to the connection string of a test database before starting Visual Studio. Apply the PokerDbContext migrations before starting the server. Existing databases need the Player schema including decimal(18,2) Balance, bigint Points, int Raiting, Wins and AccountStatus. EnsureCreated does not upgrade old tables.

Run WebPoker with the HTTPS profile. Sign in from two browser profiles, Join Table, Take a seat and Ready to deal. The bot also plays for account chips. Blinds are 10/20. Whole chips only, up to 100 million on entry. A player needs 20 to start. A three-minute absence counts as leaving when the next request arrives.

Check with two new accounts at 1500 each. If the first small blind folds, expect 1490 and 1510 in the profiles and SQL after restarting. Run SELECT Id, Nickname, Balance FROM dbo.Players to verify. An unfinished hand is lost on restart. Use one server process only.

Run dotnet run --project Checks/Checks.csproj for the in-memory checks.

## Development-only chip deposits

Use fictional TEST- cards only. Set WEBPOKER_BANK_SQL and WEBPOKER_SQL to **separate development databases on the same SQL Server instance** using the same server name. The bank connection must also be able to update dbo.Players in the poker database. One whole AMD buys one chip. No real card gateway or SMS is involved.

From Visual Studio Package Manager Console with WebPoker selected:

    Update-Database -Context PokerDbContext
    Update-Database -Context BankDbContext

In an empty training bank add a fictional card, for example:

    INSERT INTO dbo.Cards (CardNumber, ExpiresOn, Balance, CVV)
    OUTPUT inserted.Id VALUES ('TEST-DEMO', '20991231', 5000, '012');

In Development, sign in and select Add chips next to Join Table. Enter the numeric test card ID and its three-digit test CVV. Use the transaction ID shown in the dialog to look up ConfirmationCode in the training database and enter it within three minutes. The account refreshes its balance after confirmation.

To test the API directly, keep the session cookie and send JSON in Development:

1. POST /api/payment/deposit with {"bankCardId":1,"amount":50,"cvv":"012"} using the returned card ID.
2. Read the six-digit test code in the training database for the returned transactionId. Codes are stored in plaintext for this local exercise and expire after three minutes.
3. POST /api/payment/confirm with {"transactionId":"<returned GUID>","code":"<six digits>"}. Only the initiating player can confirm. Check that the card balance fell by 50 and the player balance rose by 50. A replay should return 400.

Run dotnet run --project Checks for the table and API checks. To also test wrong codes, ownership, rollback, credit and replay, set WEBPOKER_TEST_SERVER to the instance name of a disposable SQL Server with integrated authentication and database creation permissions. This test creates and removes two uniquely named test databases.
