using Microsoft.EntityFrameworkCore;
using WebPoker.DomainModels;
namespace WebPoker.DataBaseContext
{
    public class BankDbContext : DbContext
    {
        public DbSet<BankCard> Cards => Set<BankCard>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(
                Environment.GetEnvironmentVariable("WEBPOKER_BANK_SQL") ??
                @"Server=LENOVO\MSSQLSERVER02;Database=TrainingBankDb;Trusted_Connection=True;TrustServerCertificate=True");
        }
    }
}
