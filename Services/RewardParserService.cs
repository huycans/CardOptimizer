using CardOptimizer.Models;
using System.Text.RegularExpressions;

namespace CardOptimizer.Services;

public class RewardParserService
{
    // Maps keyword patterns to PurchaseCategory
    private static readonly List<(string[] Keywords, PurchaseCategory Category)> CategoryKeywords = new()
    {
        (new[] { "gas station", "gas", "fuel", "filling station" }, PurchaseCategory.Gas),
        (new[] { "grocer", "supermarket", "grocery" }, PurchaseCategory.Grocery),
        (new[] { "dining", "restaurant", "food delivery", "eat" }, PurchaseCategory.Dining),
        (new[] { "travel", "hotel", "airline", "flight", "airport", "car rental", "cruise", "transit" }, PurchaseCategory.Travel),
        (new[] { "entertainment", "concert", "theme park", "sporting event" }, PurchaseCategory.Entertainment),
        (new[] { "online shopping", "online purchase", "online retail", "amazon", "internet" }, PurchaseCategory.Online),
        (new[] { "drugstore", "pharmacy", "drug store" }, PurchaseCategory.Drugstores),
        (new[] { "streaming", "subscription", "netflix", "hulu", "spotify" }, PurchaseCategory.Streaming),
        (new[] { "everything else", "all other", "all purchase", "all spend", "every purchase", "everywhere" }, PurchaseCategory.General),
    };

    public List<ScrapedReward> ParseRewards(string description)
    {
        var rewards = new List<ScrapedReward>();
        if (string.IsNullOrWhiteSpace(description)) return rewards;

        var lower = description.ToLowerInvariant();

        // Find all multiplier mentions: "3x", "5%", "3 points per $1"
        var multiplierPattern = new Regex(@"(\d+(?:\.\d+)?)\s*(?:x|%|points?\s+per\s+\$1)", RegexOptions.IgnoreCase);
        var matches = multiplierPattern.Matches(description);

        foreach (Match match in matches)
        {
            if (!decimal.TryParse(match.Groups[1].Value, out decimal multiplier)) continue;

            // Get surrounding context (~80 chars after the multiplier) to identify category
            int contextStart = Math.Max(0, match.Index - 10);
            int contextEnd = Math.Min(lower.Length, match.Index + match.Length + 100);
            string context = lower.Substring(contextStart, contextEnd - contextStart);

            var category = DetectCategory(context);
            if (category == null) continue;

            // Avoid duplicate categories — keep the highest multiplier
            var existing = rewards.FirstOrDefault(r => r.Category == category.ToString());
            if (existing != null)
            {
                if (multiplier > existing.Multiplier)
                    existing.Multiplier = multiplier;
            }
            else
            {
                rewards.Add(new ScrapedReward { Category = category.ToString()!, Multiplier = multiplier });
            }
        }

        // If no General/base reward found, try to infer from "everything else" or "all other"
        if (!rewards.Any(r => r.Category == nameof(PurchaseCategory.General)))
        {
            var baseMatch = Regex.Match(lower, @"(\d+(?:\.\d+)?)\s*(?:x|%)\s+(?:on\s+)?(?:everything|all other|all purchase|every purchase)");
            if (baseMatch.Success && decimal.TryParse(baseMatch.Groups[1].Value, out decimal baseMultiplier))
            {
                rewards.Add(new ScrapedReward { Category = nameof(PurchaseCategory.General), Multiplier = baseMultiplier });
            }
        }

        return rewards;
    }

    private string? DetectCategory(string context)
    {
        foreach (var (keywords, category) in CategoryKeywords)
        {
            foreach (var keyword in keywords)
            {
                if (context.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    return category.ToString();
            }
        }
        return null;
    }

    public PurchaseCategory? MapToPurchaseCategory(string categoryName)
    {
        return Enum.TryParse<PurchaseCategory>(categoryName, true, out var result) ? result : null;
    }
}
