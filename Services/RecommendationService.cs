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
        {
            return new RecommendationResult
            {
                Explanation = "You don't have any cards added. Please add some cards first!"
            };
        }

        var today = DateTime.Today;

        // Get all reward categories for user's cards
        var cardRewards = await _context.RewardCategories
            .Include(rc => rc.CreditCard)
            .ThenInclude(cc => cc.Bank)
            .Where(rc => userCardIds.Contains(rc.CreditCardId))
            .Where(rc => rc.Category == category || rc.Category == PurchaseCategory.General)
            .Where(rc => !rc.IsRotating || 
                   (rc.EffectiveStartDate <= today && rc.EffectiveEndDate >= today))
            .ToListAsync();

        if (!cardRewards.Any())
        {
            return new RecommendationResult
            {
                Explanation = "None of your cards offer rewards for this category."
            };
        }

        // Group by card and take the best multiplier for each card
        var cardMultipliers = cardRewards
            .GroupBy(rc => rc.CreditCard)
            .Select(g => new
            {
                Card = g.Key,
                BestReward = g.OrderByDescending(rc => rc.Multiplier).First()
            })
            .OrderByDescending(x => x.BestReward.Multiplier)
            .ToList();

        var best = cardMultipliers.First();
        var alternatives = cardMultipliers.Skip(1).Take(2).ToList();

        var explanation = best.BestReward.IsRotating
            ? $"Use {best.Card.Name} for {best.BestReward.Multiplier}x rewards on {category} (rotating category active until {best.BestReward.EffectiveEndDate:MM/dd/yyyy})"
            : $"Use {best.Card.Name} for {best.BestReward.Multiplier}x rewards on {category}";

        return new RecommendationResult
        {
            BestCard = best.Card,
            Multiplier = best.BestReward.Multiplier,
            Explanation = explanation,
            IsRotating = best.BestReward.IsRotating,
            EffectiveEndDate = best.BestReward.EffectiveEndDate,
            AlternativeCards = alternatives.Select(a => (a.Card, a.BestReward.Multiplier)).ToList()
        };
    }
}
