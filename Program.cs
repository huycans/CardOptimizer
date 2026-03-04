using Microsoft.EntityFrameworkCore;
using CardOptimizer.Data;
using CardOptimizer.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Add DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")),
    ServiceLifetime.Scoped);

// Add application services
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddSingleton<RewardParserService>();
builder.Services.AddScoped<ICardScraperService, CardRatingsScraperService>();
builder.Services.AddScoped<IIssuerCardScraperService, CardRatingsIssuerScraperService>();
builder.Services.AddScoped<ISpecializedCardScraperService, DiscoverItCashBackScraperService>();
builder.Services.AddScoped<ISpecializedCardScraperService, ChaseFreedomFlexScraperService>();

// Add session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
