using System.ComponentModel.DataAnnotations;

namespace CardOptimizer.Models;

public class RewardCategory
{
    public int Id { get; set; }
    
    public int CreditCardId { get; set; }
    public CreditCard CreditCard { get; set; } = null!;
    
    public PurchaseCategory Category { get; set; }
    
    [Required]
    public decimal Multiplier { get; set; }
    
    public bool IsRotating { get; set; }
    
    public DateTime? EffectiveStartDate { get; set; }
    
    public DateTime? EffectiveEndDate { get; set; }
    
    [MaxLength(500)]
    public string? SourceUrl { get; set; }

    [MaxLength(200)]
    public string? MerchantName { get; set; }
}
