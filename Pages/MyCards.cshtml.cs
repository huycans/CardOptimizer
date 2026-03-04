using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CardOptimizer.Data;
using CardOptimizer.Models;
using CardOptimizer.Helpers;

namespace CardOptimizer.Pages;

public class MyCardsModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public MyCardsModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public List<CreditCard> UserCards { get; set; } = new();
    public List<Bank> AvailableBanks { get; set; } = new();
    public List<CreditCard> AvailableCards { get; set; } = new();

    [BindProperty]
    public int SelectedBankId { get; set; }

    [BindProperty]
    public int SelectedCardId { get; set; }

    public async Task OnGetAsync()
    {
        await LoadDataAsync();
    }

    public async Task<IActionResult> OnPostAddCardAsync()
    {
        if (SelectedCardId <= 0)
        {
            ModelState.AddModelError(string.Empty, "Please select a card");
            await LoadDataAsync();
            return Page();
        }

        var userCardIds = HttpContext.Session.GetObject<List<int>>("UserCards") ?? new List<int>();
        
        if (!userCardIds.Contains(SelectedCardId))
        {
            userCardIds.Add(SelectedCardId);
            HttpContext.Session.SetObject("UserCards", userCardIds);
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRestoreFromLocalStorageAsync([FromForm] string restoredIds)
    {
        if (string.IsNullOrWhiteSpace(restoredIds)) return RedirectToPage();

        try
        {
            var ids = System.Text.Json.JsonSerializer.Deserialize<List<int>>(restoredIds) ?? new List<int>();
            // Validate IDs exist in DB
            var validIds = await _context.CreditCards
                .Where(c => ids.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync();
            HttpContext.Session.SetObject("UserCards", validIds);
        }
        catch { /* ignore malformed data */ }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveCardAsync(int cardId)
    {
        var userCardIds = HttpContext.Session.GetObject<List<int>>("UserCards") ?? new List<int>();
        userCardIds.Remove(cardId);
        HttpContext.Session.SetObject("UserCards", userCardIds);

        return RedirectToPage();
    }

    private async Task LoadDataAsync()
    {
        var userCardIds = HttpContext.Session.GetObject<List<int>>("UserCards") ?? new List<int>();
        
        UserCards = await _context.CreditCards
            .Include(c => c.Bank)
            .Where(c => userCardIds.Contains(c.Id))
            .ToListAsync();

        AvailableBanks = await _context.Banks.ToListAsync();
        AvailableCards = await _context.CreditCards.Include(c => c.Bank).ToListAsync();
    }
}
