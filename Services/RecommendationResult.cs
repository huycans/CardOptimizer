using CardOptimizer.Models;

namespace CardOptimizer.Services;

public class RecommendationEntry
{
    public CreditCard Card { get; set; } = null!;
    public decimal Multiplier { get; set; }
    public bool IsRotating { get; set; }
    public DateTime? EffectiveEndDate { get; set; }
    public string? MerchantName { get; set; }
}

public class RecommendationResult
{
    public List<RecommendationEntry> RankedCards { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
