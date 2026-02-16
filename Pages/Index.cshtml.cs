using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using CardOptimizer.Models;
using CardOptimizer.Services;
using CardOptimizer.Helpers;

namespace CardOptimizer.Pages;

public class IndexModel : PageModel
{
    private readonly IRecommendationService _recommendationService;

    public IndexModel(IRecommendationService recommendationService)
    {
        _recommendationService = recommendationService;
    }

    [BindProperty]
    public PurchaseCategory SelectedCategory { get; set; }

    public RecommendationResult? Result { get; set; }
    public int UserCardCount { get; set; }

    public void OnGet()
    {
        var userCardIds = HttpContext.Session.GetObject<List<int>>("UserCards") ?? new List<int>();
        UserCardCount = userCardIds.Count;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var userCardIds = HttpContext.Session.GetObject<List<int>>("UserCards") ?? new List<int>();
        UserCardCount = userCardIds.Count;

        if (!userCardIds.Any())
        {
            ModelState.AddModelError(string.Empty, "Please add some cards first!");
            return Page();
        }

        Result = await _recommendationService.GetBestCardAsync(userCardIds, SelectedCategory);
        return Page();
    }
}
