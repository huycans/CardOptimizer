using System.ComponentModel.DataAnnotations;

namespace CardOptimizer.Models;

public class CreditCard
{
    public int Id { get; set; }
    
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    public int BankId { get; set; }
    public Bank Bank { get; set; } = null!;
    
    public ICollection<RewardCategory> RewardCategories { get; set; } = new List<RewardCategory>();
}
