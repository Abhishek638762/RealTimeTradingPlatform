
using RealTimeTradingPlatform.Services;
using RealTimeTradingPlatform.Hubs;
using RealTimeTradingPlatform.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. CONTROLLERS
// ==========================================

builder.Services.AddControllers();


// ==========================================
// 2. DATABASE CONFIGURATION
// ==========================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Database connection string is missing.");
}

builder.Services.AddDbContext<TradingDbContext>(options =>
    options.UseSqlServer(connectionString));


// ==========================================
// 3. SWAGGER CONFIGURATION
// ==========================================

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


// ==========================================
// 4. ACTTRADER CONFIGURATION
// ==========================================

var baseUrl =
    builder.Configuration["ActTrader:BaseUrl"];

if (string.IsNullOrWhiteSpace(baseUrl))
{
    throw new InvalidOperationException(
        "ActTrader BaseUrl is missing in appsettings.json.");
}

if (!Uri.TryCreate(
    baseUrl,
    UriKind.Absolute,
    out var apiBaseUri))
{
    throw new InvalidOperationException(
        "Invalid ActTrader BaseUrl.");
}


// ==========================================
// 5. TRADING CONFIGURATION SERVICE
// ==========================================

builder.Services.AddSingleton<TradingConfigurationService>();


// ==========================================
// 6. ACTTRADER HTTP CLIENT
// ==========================================

builder.Services.AddHttpClient("TradingAPI", client =>
{
    client.BaseAddress = apiBaseUri;

    client.Timeout = TimeSpan.FromSeconds(30);

    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "RealTimeTradingPlatform/1.0"
    );

    client.DefaultRequestHeaders.Accept.ParseAdd(
        "application/json"
    );
});

// ==========================================
// 7. AUTHENTICATION SERVICE
// ==========================================

builder.Services.AddScoped<TradingAuthService>();


// ==========================================
// 8. TRADE SERVICE
// ==========================================

builder.Services.AddScoped<TradeService>();


// ==========================================
// 9. POSITION SERVICE
// ==========================================

builder.Services.AddScoped<PositionService>();


// ==========================================
// 10. PRICE SERVICE
// ==========================================

builder.Services.AddSingleton<PriceService>();


// ==========================================
// 11. SIGNALR CONFIGURATION
// ==========================================

builder.Services.AddSignalR();


// ==========================================
// 12. WEBSOCKET SERVICE
// ==========================================

builder.Services.AddSingleton<TradingWebSocketService>();


// ==========================================
// 13. BACKGROUND SERVICE
// ==========================================

//builder.Services.AddHostedService<TradingBackgroundService>();
builder.Services.AddHostedService<DummyPriceBackgroundService>();


// ==========================================
// 14. BUILD APPLICATION
// ==========================================

var app = builder.Build();


// ==========================================
// 15. SWAGGER MIDDLEWARE
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


// ==========================================
// 16. STATIC FILES
// ==========================================

app.UseDefaultFiles();
app.UseStaticFiles();


// ==========================================
// 17. HTTPS REDIRECTION
// ==========================================

app.UseHttpsRedirection();


// ==========================================
// 18. AUTHORIZATION
// ==========================================

app.UseAuthorization();


// ==========================================
// 19. MAP CONTROLLERS
// ==========================================

app.MapControllers();


// ==========================================
// 20. SIGNALR HUB
// ==========================================

app.MapHub<PriceHub>("/priceHub");


// ==========================================
// 21. START APPLICATION
// ==========================================

app.Run();
