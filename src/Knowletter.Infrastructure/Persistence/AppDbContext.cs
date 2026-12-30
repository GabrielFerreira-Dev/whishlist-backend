using Knowletter.Application.Common;
using Knowletter.Domain.Events;
using Knowletter.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Knowletter.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<GiftEvent> Events => Set<GiftEvent>();

    // Traduz os erros do banco para exceções que a Application conhece.
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_users_Email" })
        {
            throw new DuplicateEmailException();
        }
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Os ids são gerados pelo domínio (ValueGeneratedNever), senão o EF trataria filhos novos como já existentes.
        model.Entity<User>(b =>
        {
            b.ToTable("users");
            b.Property(u => u.Id).ValueGeneratedNever();
            b.Property(u => u.Name).HasMaxLength(120);
            b.Property(u => u.Email).HasMaxLength(254);
            b.HasIndex(u => u.Email).IsUnique();
            b.HasIndex(u => u.PasswordResetTokenHash);
            b.HasMany(u => u.RefreshTokens).WithOne().HasForeignKey("UserId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<RefreshToken>(b =>
        {
            b.ToTable("refresh_tokens");
            b.Property(t => t.Id).ValueGeneratedOnAdd();
            b.HasIndex(t => t.TokenHash).IsUnique();
        });

        model.Entity<GiftEvent>(b =>
        {
            b.ToTable("events");
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.Name).HasMaxLength(120);
            b.Property(e => e.Description).HasMaxLength(1000);
            b.Property(e => e.PixKey).HasMaxLength(140);
            b.Property(e => e.ShareToken).HasMaxLength(32);
            b.HasIndex(e => e.ShareToken).IsUnique();
            b.HasIndex(e => e.OwnerId);
            b.HasOne<User>().WithMany().HasForeignKey(e => e.OwnerId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(e => e.Categories).WithOne().HasForeignKey("EventId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Category>(b =>
        {
            b.ToTable("categories");
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Name).HasMaxLength(80);
            b.Property(c => c.FrozenGoal).HasPrecision(12, 2);
            b.Property(c => c.Version).IsConcurrencyToken();
            b.HasMany(c => c.Options).WithOne().HasForeignKey("CategoryId").IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.HasMany(c => c.Contributions).WithOne().HasForeignKey("CategoryId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ProductOption>(b =>
        {
            b.ToTable("options");
            b.Property(o => o.Id).ValueGeneratedNever();
            b.Property(o => o.Title).HasMaxLength(300);
            b.Property(o => o.Url).HasMaxLength(2048);
            b.Property(o => o.ImageUrl).HasMaxLength(2048);
            b.Property(o => o.Store).HasMaxLength(80);
            b.Property(o => o.Brand).HasMaxLength(80);
            b.Property(o => o.Price).HasPrecision(12, 2);
            b.Property(o => o.Shipping).HasPrecision(12, 2);
        });

        model.Entity<Contribution>(b =>
        {
            b.ToTable("contributions");
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Type).HasConversion<string>().HasMaxLength(20);
            b.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(c => c.ContributorName).HasMaxLength(80);
            b.Property(c => c.Message).HasMaxLength(500);
            b.Property(c => c.Amount).HasPrecision(12, 2);
        });
    }
}
