using CardOptimizer.Models;
using System.Text.RegularExpressions;

namespace CardOptimizer.Services;

public class RewardParserService
{
    private static readonly List<(string[] Keywords, PurchaseCategory Category)> CategoryKeywords = new()
    {
        (new[] { "gas station", "gas", "fuel", "filling station" }, PurchaseCategory.Gas),
        (new[] { "grocer", "supermarket", "grocery" }, PurchaseCategory.Grocery),
        (new[] { "dining", "restaurant", "food delivery", "eat" }, PurchaseCategory.Dining),
        (new[] { "airline", "flight", "airfare", "air travel" }, PurchaseCategory.Flight),
        (new[] { "hotel", "resort", "lodging", "inn", "motel" }, PurchaseCategory.Hotel),
        (new[] { "entertainment", "concert", "theme park", "sporting event" }, PurchaseCategory.Entertainment),
        (new[] { "drugstore", "pharmacy", "drug store" }, PurchaseCategory.Drugstores),
        (new[] { "streaming", "subscription", "netflix", "hulu", "spotify" }, PurchaseCategory.Streaming),
        (new[] { "everything else", "all other", "all purchase", "all spend", "every purchase", "everywhere", "on purchases", "cash rewards on purchases", "cash back on purchases" }, PurchaseCategory.General),
    };

    // Generic travel keywords that map to BOTH Flight and Hotel
    private static readonly string[] GenericTravelKeywords =
        { "travel", "car rental", "cruise", "transit", "vacation" };

    // Portal patterns: "through Chase Travel", "through Amex Travel", "through Capital One Travel"
    // Group 1 = portal name (e.g. "Chase Travel")
    private static readonly Regex PortalPattern = new(
        @"(?:purchased?\s+)?through\s+((?:Chase|Amex|American Express|Capital One|Citi|Wells Fargo|Discover)\s+Travel(?:\s*℠|\s*®)?)",
        RegexOptions.IgnoreCase);

    // Matches: "5% at Amazon.com", "5% back at Amazon", "3% at Whole Foods Market"
    // Group 1 = multiplier digits, Group 2 = merchant name
    private static readonly Regex MerchantRewardPattern = new(
        @"(\d+(?:\.\d+)?)\s*%\s*(?:back\s+)?at\s+([A-Za-z0-9][A-Za-z0-9\s&'\-\.]{1,40}?)(?:\.com|\.net|\.org)?(?:\s*[,;]|\s+on\b|\s+for\b|$)",
        RegexOptions.IgnoreCase);

    // Matches: "4 points per $1 spent on Southwest Airlines® purchases"
    //          "2 miles per $1 on Delta purchases"
    // Group 1 = multiplier, Group 2 = merchant name
    private static readonly Regex MerchantPointsPattern = new(
        @"(\d+(?:\.\d+)?)\s*(?:points?|miles?|pts?)\s+(?:per|for every)\s+\$1\s+(?:spent\s+)?on\s+([A-Za-z0-9][A-Za-z0-9\s&'®\-\.]{1,50}?)(?:\s+purchases?|\s+transactions?|\s*[,;.]|$)",
        RegexOptions.IgnoreCase);

    public List<ScrapedReward> ParseRewards(string description)
    {
        var rewards = new List<ScrapedReward>();
        if (string.IsNullOrWhiteSpace(description)) return rewards;

        var lower = description.ToLowerInvariant();

        // --- Pass 1: merchant-specific rewards ("5% at Amazon.com") ---
        var merchantMatches = MerchantRewardPattern.Matches(description);
        var merchantMatchIndices = new HashSet<int>();
        foreach (Match m in merchantMatches)
        {
            if (!decimal.TryParse(m.Groups[1].Value, out decimal mult)) continue;
            var rawMerchant = m.Groups[2].Value.Trim().TrimEnd('.');
            if (string.IsNullOrWhiteSpace(rawMerchant)) continue;

            merchantMatchIndices.Add(m.Index);

            // Infer best category from merchant name, default to General
            var cat = DetectCategoryForMerchant(rawMerchant.ToLowerInvariant()) ?? PurchaseCategory.General;
            var merchant = NormalizeMerchant(rawMerchant);

            // Keep highest multiplier per (category, merchant) pair
            var existing = rewards.FirstOrDefault(r =>
                r.Category == cat.ToString() &&
                string.Equals(r.MerchantName, merchant, StringComparison.OrdinalIgnoreCase));
            if (existing != null) { if (mult > existing.Multiplier) existing.Multiplier = mult; }
            else rewards.Add(new ScrapedReward { Category = cat.ToString(), Multiplier = mult, MerchantName = merchant });
        }

        // --- Pass 1b: "4 points per $1 on Southwest Airlines" style ---
        foreach (Match m in MerchantPointsPattern.Matches(description))
        {
            if (!decimal.TryParse(m.Groups[1].Value, out decimal mult)) continue;
            var rawMerchant = m.Groups[2].Value.Trim().TrimEnd('.').TrimEnd('®').Trim();
            if (string.IsNullOrWhiteSpace(rawMerchant)) continue;

            merchantMatchIndices.Add(m.Index);

            var cat = DetectCategoryForMerchant(rawMerchant.ToLowerInvariant()) ?? PurchaseCategory.General;
            var merchant = NormalizeMerchant(rawMerchant);

            var existing = rewards.FirstOrDefault(r =>
                r.Category == cat.ToString() &&
                string.Equals(r.MerchantName, merchant, StringComparison.OrdinalIgnoreCase));
            if (existing != null) { if (mult > existing.Multiplier) existing.Multiplier = mult; }
            else rewards.Add(new ScrapedReward { Category = cat.ToString(), Multiplier = mult, MerchantName = merchant });
        }

        // --- Pass 2: general multiplier scan (skip positions captured by merchant pass) ---
        // Handles: 3x, 4X, 5%, "4 points per $1", "2 points for every $1", "4 miles per $1", "2 pts per $1"
        var multiplierPattern = new Regex(
            @"(\d+(?:\.\d+)?)\s*(?:x|%|(?:points?|miles?|pts?)\s+(?:per|for every)\s+\$1)",
            RegexOptions.IgnoreCase);
        foreach (Match match in multiplierPattern.Matches(description))
        {
            // Skip if this number was part of a merchant-specific match
            if (merchantMatchIndices.Any(mi => match.Index >= mi && match.Index < mi + 30)) continue;
            if (!decimal.TryParse(match.Groups[1].Value, out decimal multiplier)) continue;

            int contextStart = Math.Max(0, match.Index - 10);
            int contextEnd = Math.Min(lower.Length, match.Index + match.Length + 150);
            string context = lower.Substring(contextStart, contextEnd - contextStart);
            // Clip context at next sentence boundary to prevent "4x on X" context bleeding into next "2x on Y" sentence
            var sentenceBreak = Regex.Match(context.Substring(match.Index - contextStart + match.Length),
                @"(?:\.|\bEarn\b)", RegexOptions.IgnoreCase);
            if (sentenceBreak.Success)
                context = context.Substring(0, match.Index - contextStart + match.Length + sentenceBreak.Index);

            // Check for portal pattern in context (e.g. "5x on travel through Chase Travel℠")
            var portalMatch = PortalPattern.Match(context);
            string? portalName = portalMatch.Success ? NormalizeMerchant(portalMatch.Groups[1].Value) : null;

            // Generic travel keywords → both Flight and Hotel
            bool isGenericTravel = GenericTravelKeywords.Any(kw => context.Contains(kw, StringComparison.OrdinalIgnoreCase));
            if (isGenericTravel)
            {
                AddOrUpdate(rewards, PurchaseCategory.Flight.ToString(), multiplier, portalName);
                AddOrUpdate(rewards, PurchaseCategory.Hotel.ToString(), multiplier, portalName);
                continue;
            }

            var categories = DetectAllCategories(context);
            foreach (var category in categories)
                AddOrUpdate(rewards, category, multiplier, portalName);
        }

        // Fallback: infer General from "everything else" / "all other"
        if (!rewards.Any(r => r.Category == nameof(PurchaseCategory.General) && r.MerchantName == null))
        {
            var baseMatch = Regex.Match(lower, @"(\d+(?:\.\d+)?)\s*(?:x|%)\s+(?:on\s+)?(?:everything|all other|all purchase|every purchase)");
            if (baseMatch.Success && decimal.TryParse(baseMatch.Groups[1].Value, out decimal baseMultiplier))
                rewards.Add(new ScrapedReward { Category = nameof(PurchaseCategory.General), Multiplier = baseMultiplier });
        }

        return rewards;
    }

    // Returns first matching category (used internally)
    private string? DetectCategory(string context)
    {
        foreach (var (keywords, category) in CategoryKeywords)
            foreach (var keyword in keywords)
                if (context.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    return category.ToString();
        return null;
    }

    // Returns ALL matching categories in context (handles "2x at gas stations and restaurants")
    private List<string> DetectAllCategories(string context)
    {
        var found = new List<string>();
        foreach (var (keywords, category) in CategoryKeywords)
            foreach (var keyword in keywords)
                if (context.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    var cat = category.ToString();
                    if (!found.Contains(cat)) found.Add(cat);
                    break; // next category group
                }
        return found;
    }

    private void AddOrUpdate(List<ScrapedReward> rewards, string category, decimal multiplier, string? merchantName)
    {
        var existing = rewards.FirstOrDefault(r =>
            r.Category == category &&
            string.Equals(r.MerchantName, merchantName, StringComparison.OrdinalIgnoreCase));
        if (existing != null) { if (multiplier > existing.Multiplier) existing.Multiplier = multiplier; }
        else rewards.Add(new ScrapedReward { Category = category, Multiplier = multiplier, MerchantName = merchantName });
    }

    private PurchaseCategory? DetectCategoryForMerchant(string merchantLower)
    {
        // Hotel merchants
        if (merchantLower.Contains("marriott") || merchantLower.Contains("hilton") ||
            merchantLower.Contains("hyatt") || merchantLower.Contains("ihg") ||
            merchantLower.Contains("wyndham") || merchantLower.Contains("radisson") ||
            merchantLower.Contains("best western") || merchantLower.Contains("hotel"))
            return PurchaseCategory.Hotel;
        // Airline merchants
        if (merchantLower.Contains("united") || merchantLower.Contains("delta") ||
            merchantLower.Contains("american airlines") || merchantLower.Contains("southwest") ||
            merchantLower.Contains("jetblue") || merchantLower.Contains("alaska airlines") ||
            merchantLower.Contains("british airways") || merchantLower.Contains("air france") ||
            merchantLower.Contains("lufthansa") || merchantLower.Contains("airline"))
            return PurchaseCategory.Flight;
        // Grocery merchants
        if (merchantLower.Contains("whole foods") || merchantLower.Contains("trader joe") ||
            merchantLower.Contains("kroger") || merchantLower.Contains("safeway") ||
            merchantLower.Contains("wegmans") || merchantLower.Contains("sprouts"))
            return PurchaseCategory.Grocery;
        // Dining delivery
        if (merchantLower.Contains("grubhub") || merchantLower.Contains("doordash") ||
            merchantLower.Contains("uber eats") || merchantLower.Contains("seamless"))
            return PurchaseCategory.Dining;
        // Streaming
        if (merchantLower.Contains("netflix") || merchantLower.Contains("hulu") ||
            merchantLower.Contains("spotify") || merchantLower.Contains("disney") ||
            merchantLower.Contains("hbo") || merchantLower.Contains("peacock") ||
            merchantLower.Contains("paramount"))
            return PurchaseCategory.Streaming;
        return null;
    }

    private static string NormalizeMerchant(string raw)
    {
        var s = raw.Trim().TrimEnd('.');
        // Remove .com/.net/.org suffix
        s = Regex.Replace(s, @"\.(com|net|org|co)$", "", RegexOptions.IgnoreCase).Trim();
        if (s.Length == 0) return raw;
        return char.ToUpperInvariant(s[0]) + s[1..];
    }

    public PurchaseCategory? MapToPurchaseCategory(string categoryName)
    {
        return Enum.TryParse<PurchaseCategory>(categoryName, true, out var result) ? result : null;
    }
}
