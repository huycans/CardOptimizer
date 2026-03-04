using CardOptimizer.Data;
using CardOptimizer.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CardOptimizer.Pages.Admin;

public class RotatingCategoriesModel : PageModel
{
    private readonly ApplicationDbContext _db;

    public List<RewardCategory> RotatingRewards { get; private set; } = new();
    public List<CreditCard> Cards { get; private set; } = new();
    public string? StatusMessage { get; private set; }

    public RotatingCategoriesModel(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task OnGetAsync()
    {
        await LoadDataAsync();
    }

    public async Task<IActionResult> OnPostAddAsync(int cardId, PurchaseCategory category, decimal multiplier, DateTime startDate, DateTime endDate)
    {
        _db.RewardCategories.Add(new RewardCategory
        {
            CreditCardId = cardId,
            Category = category,
            Multiplier = multiplier,
            IsRotating = true,
            EffectiveStartDate = startDate,
            EffectiveEndDate = endDate,
        });
        await _db.SaveChangesAsync();
        StatusMessage = "Rotating category added.";
        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateMultiplierAsync(int rewardId, decimal multiplier)
    {
        var reward = await _db.RewardCategories.FindAsync(rewardId);
        if (reward != null)
        {
            reward.Multiplier = multiplier;
            await _db.SaveChangesAsync();
            StatusMessage = "Multiplier updated.";
        }
        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateDatesAsync(int rewardId, DateTime startDate, DateTime endDate)
    {
        var reward = await _db.RewardCategories.FindAsync(rewardId);
        if (reward != null)
        {
            reward.EffectiveStartDate = startDate;
            reward.EffectiveEndDate = endDate;
            await _db.SaveChangesAsync();
            StatusMessage = "Dates updated.";
        }
        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int rewardId)
    {
        var reward = await _db.RewardCategories.FindAsync(rewardId);
        if (reward != null)
        {
            _db.RewardCategories.Remove(reward);
            await _db.SaveChangesAsync();
            StatusMessage = "Entry deleted.";
        }
        await LoadDataAsync();
        return Page();
    }

    private async Task LoadDataAsync()
    {
        RotatingRewards = await _db.RewardCategories
            .Include(r => r.CreditCard).ThenInclude(c => c.Bank)
            .Where(r => r.IsRotating)
            .OrderBy(r => r.CreditCard.Bank.Name)
            .ThenBy(r => r.CreditCard.Name)
            .ThenBy(r => r.EffectiveStartDate)
            .ToListAsync();

        Cards = await _db.CreditCards
            .Include(c => c.Bank)
            .OrderBy(c => c.Bank.Name).ThenBy(c => c.Name)
            .ToListAsync();
    }
}
