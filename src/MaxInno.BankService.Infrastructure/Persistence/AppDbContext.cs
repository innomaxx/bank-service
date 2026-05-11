
using Microsoft.EntityFrameworkCore;

using MaxInno.BankService.Application.Entities;

namespace MaxInno.BankService.Infrastructure.Persistence;

public class AppDbContext(
    DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("transactions");
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.Amount).HasPrecision(18, 4);
            entity.Property(transaction => transaction.Currency).HasMaxLength(3);
            entity.Property(transaction => transaction.ExternalId).HasMaxLength(100);
            entity.Property(transaction => transaction.SourceChannel).HasMaxLength(100);
        
            entity.HasIndex(transaction => transaction.CustomerId);
        
            entity.HasIndex(transaction => new { transaction.CustomerId, transaction.ExternalId })
                .IsUnique()
                .HasFilter("\"ExternalId\" IS NOT NULL"); 
            
            entity.HasIndex(transaction => new { transaction.CustomerId, transaction.TransactionDate, transaction.Amount, transaction.Currency })
                .IsUnique()
                .HasFilter("\"ExternalId\" IS NULL");
        });
    }
}
