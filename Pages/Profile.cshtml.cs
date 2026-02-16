using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;
using CardOptimizer.Helpers;
using CardOptimizer.Data;
using Microsoft.EntityFrameworkCore;

namespace CardOptimizer.Pages;

public class UserProfile
{
    public List<int> CardIds { get; set; } = new();
    public DateTime ExportedAt { get; set; }
}

public class ProfileModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public ProfileModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public int CardCount { get; set; }

    public void OnGet()
    {
        var userCardIds = HttpContext.Session.GetObject<List<int>>("UserCards") ?? new List<int>();
        CardCount = userCardIds.Count;
    }

    public IActionResult OnPostExport()
    {
        var userCardIds = HttpContext.Session.GetObject<List<int>>("UserCards") ?? new List<int>();
        
        var profile = new UserProfile
        {
            CardIds = userCardIds,
            ExportedAt = DateTime.Now
        };

        var json = JsonSerializer.Serialize(profile, new JsonSerializerOptions { WriteIndented = true });
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);

        return File(bytes, "application/json", "card-profile.json");
    }

    public async Task<IActionResult> OnPostImportAsync(IFormFile uploadedFile)
    {
        if (uploadedFile == null || uploadedFile.Length == 0)
        {
            TempData["Error"] = "Please select a file to upload";
            return RedirectToPage();
        }

        try
        {
            using var stream = uploadedFile.OpenReadStream();
            var profile = await JsonSerializer.DeserializeAsync<UserProfile>(stream);

            if (profile == null || profile.CardIds == null)
            {
                TempData["Error"] = "Invalid profile file";
                return RedirectToPage();
            }

            // Validate that all card IDs exist in database
            var validCardIds = await _context.CreditCards
                .Where(c => profile.CardIds.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync();

            if (validCardIds.Count != profile.CardIds.Count)
            {
                TempData["Warning"] = $"Some cards from the profile no longer exist. Loaded {validCardIds.Count} of {profile.CardIds.Count} cards.";
            }
            else
            {
                TempData["Success"] = $"Successfully loaded {validCardIds.Count} card(s) from profile!";
            }

            HttpContext.Session.SetObject("UserCards", validCardIds);
            return RedirectToPage("/MyCards");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error reading profile: {ex.Message}";
            return RedirectToPage();
        }
    }
}
