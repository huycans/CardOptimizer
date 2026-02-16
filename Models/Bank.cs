using System.ComponentModel.DataAnnotations;

namespace CardOptimizer.Models;

public class Bank
{
    public int Id { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(500)]
    public string? LogoUrl { get; set; }
    
    public ICollection<CreditCard> CreditCards { get; set; } = new List<CreditCard>();
}
