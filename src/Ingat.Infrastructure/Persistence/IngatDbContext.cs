using Ingat.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace Ingat.Infrastructure.Persistence;

public sealed class IngatDbContext : DbContext
{
    public IngatDbContext(DbContextOptions<IngatDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.ToTable("user_accounts");

            entity.HasKey(account => account.Id);

            entity.Property(account => account.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(account => account.Username)
                .HasColumnName("username")
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(account => account.NormalizedUsername)
                .HasColumnName("normalized_username")
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(account => account.NormalizedUsername)
                .IsUnique()
                .HasDatabaseName("ux_user_accounts_normalized_username");

            entity.Property(account => account.PasswordHash)
                .HasColumnName("password_hash")
                .HasMaxLength(512)
                .IsRequired();

            entity.Property(account => account.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .IsRequired();

            entity.Property(account => account.HasCompletedLoginPhishingTutorial)
                .HasColumnName("login_phishing_tutorial_completed")
                .HasDefaultValue(false)
                .IsRequired();
        });
    }
}
