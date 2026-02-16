using CardOptimizer.Models;

namespace CardOptimizer.Services;

public interface IRecommendationService
{
    Task<RecommendationResult> GetBestCardAsync(List<int> userCardIds, PurchaseCategory category);
}
