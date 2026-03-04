using CardOptimizer.Models;

namespace CardOptimizer.Services;

public class RecommendationResult
{
    public CreditCard? BestCard { get; set; }
    public decimal Multiplier { get; set; }
    public string Explanation { get; set; } = string.Empty;
    public List<(CreditCard Card, decimal Multiplier)> AlternativeCards { get; set; } = new();
    public bool IsRotating { get; set; }
    public DateTime? EffectiveEndDate { get; set; }
}
