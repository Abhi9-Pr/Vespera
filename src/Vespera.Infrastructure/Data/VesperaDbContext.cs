using Microsoft.EntityFrameworkCore;
using Vespera.Core.Entities;

namespace Vespera.Infrastructure.Data
{
    public class VesperaDbContext : DbContext
    {
        public VesperaDbContext(DbContextOptions<VesperaDbContext> options) : base(options)
        {
        }

        public DbSet<AppUser> AppUsers => Set<AppUser>();
        public DbSet<Application> Applications => Set<Application>();
        public DbSet<UserSubscription> UserSubscriptions => Set<UserSubscription>();
        public DbSet<TransactionLedger> TransactionLedgers => Set<TransactionLedger>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // 1. AppUser Configuration
            modelBuilder.Entity<AppUser>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasColumnType("nvarchar(450)"); // Standard Identity GUID maps [cite: 57]
                entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
                entity.HasIndex(e => e.Email).IsUnique(); // Unique contact constraint [cite: 59]
                entity.HasIndex(e => e.StripeCustomerId); // Indexed for rapid webhook execution [cite: 58]
            });

            // 2. Application Configuration
            modelBuilder.Entity<Application>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Category).IsRequired().HasMaxLength(100);
            });

            // 3. UserSubscription Configuration
            modelBuilder.Entity<UserSubscription>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(50);

                // Avoid precision loss on monetary metrics [cite: 74, 87]
                entity.Property(e => e.MonthlyCost).HasColumnType("decimal(18,2)");

                // THE WEBHOOK INDEX: Non-clustered, unique index for O(1) webhook lookup [cite: 84, 86]
                entity.HasIndex(e => e.StripeSubscriptionId).IsUnique();

                // Relationships with Cascade Delete
                entity.HasOne(d => d.User)
                    .WithMany(p => p.Subscriptions)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade); // Cascade reference to AppUser.Id [cite: 70]

                entity.HasOne(d => d.Application)
                    .WithMany(p => p.Subscriptions)
                    .HasForeignKey(d => d.ApplicationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 4. TransactionLedger Configuration
            modelBuilder.Entity<TransactionLedger>(entity =>
            {
                entity.HasKey(e => e.Id);

                // Avoid floating point rounding errors during financial tracking [cite: 81, 88]
                entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");

                entity.HasOne(d => d.Subscription)
                    .WithMany(p => p.Transactions)
                    .HasForeignKey(d => d.SubscriptionId)
                    .OnDelete(DeleteBehavior.Cascade); // Map to plan record [cite: 80]
            });
        }
    }
}