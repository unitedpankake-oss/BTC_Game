using JanIvanProject.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace JanIvanProject.Api.Data;

public class LotteryDbContext : DbContext
{
    public LotteryDbContext(DbContextOptions<LotteryDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<DrawResult> DrawResults => Set<DrawResult>();
    public DbSet<DrawWinner> DrawWinners => Set<DrawWinner>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.WalletAddress).IsUnique();
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.HasIndex(e => e.PaymentTxId);
            entity.HasOne(e => e.User)
                  .WithMany(u => u.Tickets)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.DrawResult)
                  .WithMany(d => d.Tickets)
                  .HasForeignKey(e => e.DrawResultId)
                  .IsRequired(false)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasIndex(e => e.TxId);
            entity.HasOne(e => e.User)
                  .WithMany(u => u.Transactions)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.DrawResult)
                  .WithMany(d => d.Transactions)
                  .HasForeignKey(e => e.DrawResultId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<DrawResult>(entity =>
        {
            entity.HasIndex(e => e.DrawDateUtc);
        });

        modelBuilder.Entity<DrawWinner>(entity =>
        {
            entity.HasOne(e => e.DrawResult)
                  .WithMany(d => d.Winners)
                  .HasForeignKey(e => e.DrawResultId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
