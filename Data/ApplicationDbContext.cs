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
    }
}
