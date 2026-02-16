using Microsoft.EntityFrameworkCore;
using CardOptimizer.Models;

namespace CardOptimizer.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Bank> Banks { get; set; }
    public DbSet<CreditCard> CreditCards { get; set; }
    public DbSet<RewardCategory> RewardCategories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Seed Chase Bank
        modelBuilder.Entity<Bank>().HasData(
            new Bank { Id = 1, Name = "Chase", LogoUrl = "https://www.chase.com/etc/designs/chase-ux/images/chase-logo.svg" }
        );

        // Seed Chase Credit Cards
        modelBuilder.Entity<CreditCard>().HasData(
            new CreditCard
            {
                Id = 1,
                BankId = 1,
                Name = "Chase Freedom Flex",
                Description = "5% cash back on rotating quarterly categories (up to $1,500), 5% on travel through Chase, 3% on dining and drugstores, 1% on everything else"
            },
            new CreditCard
            {
                Id = 2,
                BankId = 1,
                Name = "Chase Freedom Unlimited",
                Description = "1.5% cash back on all purchases, 3% on dining and drugstores, 5% on travel through Chase"
            },
            new CreditCard
            {
                Id = 3,
                BankId = 1,
                Name = "Chase Sapphire Preferred",
                Description = "3X points on dining, 3X on online grocery, 3X on select streaming, 2X on travel, 1X on everything else"
            },
            new CreditCard
            {
                Id = 4,
                BankId = 1,
                Name = "Chase Sapphire Reserve",
                Description = "3X points on travel, 10X on hotels and car rentals through Chase, 3X on dining, 1X on everything else"
            }
        );

        // Seed Reward Categories
        var rewardCategories = new List<RewardCategory>
        {
            // Chase Freedom Flex - Rotating Q1 2026 (Jan-Mar): Grocery
            new RewardCategory { Id = 1, CreditCardId = 1, Category = PurchaseCategory.Grocery, Multiplier = 5.0m, IsRotating = true, EffectiveStartDate = new DateTime(2026, 1, 1), EffectiveEndDate = new DateTime(2026, 3, 31), SourceUrl = "https://creditcards.chase.com/cash-back-credit-cards/freedom/flex" },
            
            // Chase Freedom Flex - Static categories
            new RewardCategory { Id = 2, CreditCardId = 1, Category = PurchaseCategory.Dining, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 3, CreditCardId = 1, Category = PurchaseCategory.Drugstores, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 4, CreditCardId = 1, Category = PurchaseCategory.Travel, Multiplier = 5.0m, IsRotating = false },
            new RewardCategory { Id = 5, CreditCardId = 1, Category = PurchaseCategory.General, Multiplier = 1.0m, IsRotating = false },

            // Chase Freedom Unlimited
            new RewardCategory { Id = 6, CreditCardId = 2, Category = PurchaseCategory.Dining, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 7, CreditCardId = 2, Category = PurchaseCategory.Drugstores, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 8, CreditCardId = 2, Category = PurchaseCategory.Travel, Multiplier = 5.0m, IsRotating = false },
            new RewardCategory { Id = 9, CreditCardId = 2, Category = PurchaseCategory.General, Multiplier = 1.5m, IsRotating = false },

            // Chase Sapphire Preferred
            new RewardCategory { Id = 10, CreditCardId = 3, Category = PurchaseCategory.Dining, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 11, CreditCardId = 3, Category = PurchaseCategory.Grocery, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 12, CreditCardId = 3, Category = PurchaseCategory.Streaming, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 13, CreditCardId = 3, Category = PurchaseCategory.Travel, Multiplier = 2.0m, IsRotating = false },
            new RewardCategory { Id = 14, CreditCardId = 3, Category = PurchaseCategory.General, Multiplier = 1.0m, IsRotating = false },

            // Chase Sapphire Reserve
            new RewardCategory { Id = 15, CreditCardId = 4, Category = PurchaseCategory.Travel, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 16, CreditCardId = 4, Category = PurchaseCategory.Dining, Multiplier = 3.0m, IsRotating = false },
            new RewardCategory { Id = 17, CreditCardId = 4, Category = PurchaseCategory.General, Multiplier = 1.0m, IsRotating = false }
        };

        modelBuilder.Entity<RewardCategory>().HasData(rewardCategories);
    }
}
