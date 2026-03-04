using Microsoft.EntityFrameworkCore;
using CardOptimizer.Data;
using CardOptimizer.Models;

namespace CardOptimizer.Services;

public class RecommendationService : IRecommendationService
{
    private readonly ApplicationDbContext _context;

    public RecommendationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RecommendationResult> GetBestCardAsync(List<int> userCardIds, PurchaseCategory category)
    {
        if (userCardIds == null || !userCardIds.Any())
            return new RecommendationResult { ErrorMessage = "You don't have any cards added. Please add some cards first!" };

        var today = DateTime.Today;

        var cardRewards = await _context.RewardCategories
            .Include(rc => rc.CreditCard)
            .ThenInclude(cc => cc.Bank)
            .Where(rc => userCardIds.Contains(rc.CreditCardId))
            .Where(rc => rc.Category == category || rc.Category == PurchaseCategory.General)
            .Where(rc => !rc.IsRotating ||
                   (rc.EffectiveStartDate <= today && rc.EffectiveEndDate >= today))
            .ToListAsync();

        if (!cardRewards.Any())
            return new RecommendationResult { ErrorMessage = "None of your cards offer rewards for this category." };

        // Per card: pick the best reward row, then rank all cards descending by multiplier
        var ranked = cardRewards
            .GroupBy(rc => rc.CreditCard)
            .Select(g =>
            {
                var best = g.OrderByDescending(rc => rc.Multiplier).First();
                return new RecommendationEntry
                {
                    Card = g.Key,
                    Multiplier = best.Multiplier,
                    IsRotating = best.IsRotating,
                    EffectiveEndDate = best.EffectiveEndDate,
                    MerchantName = best.MerchantName
                };
            })
            .OrderByDescending(e => e.Multiplier)
            .ToList();

        return new RecommendationResult { RankedCards = ranked };
    }
}
