using Microsoft.EntityFrameworkCore;
using WebPoker.Models;
namespace WebPoker.DataBaseContext
{
    public class PokerDbContext :DbContext
    {
        public DbSet<Player> Players => Set<Player>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Player>().Property(p => p.Balance).HasPrecision(18, 2).IsConcurrencyToken();
        }
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(Environment.GetEnvironmentVariable("WEBPOKER_SQL") ?? "Server=LENOVO\\MSSQLSERVER02;Database=PokerDbDev;Trusted_Connection=True;TrustServerCertificate=True");
        }
    }
}
