
using Gameflow.Api.Accounts;
using Gameflow.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Gameflow.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ===== Services registreren =====

// Controllers voor Competities, Teams en Startprofielen
builder.Services.AddControllers();

// Swagger en validatie
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddValidation();

// Strikte verwerking van getallen in JSON
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.NumberHandling =
        System.Text.Json.Serialization.JsonNumberHandling.Strict;
});

// EF Core met SQL Server
builder.Services.AddDbContext<GameflowDb>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("Gameflow")));

builder.Services.AddScoped<IStartprofielService, StartprofielService>();

builder.Services.AddScoped<IEventService, EventService>();

builder.Services.AddScoped<IOverzichtService, OverzichtService>();

builder.Services.AddScoped<IDoelService, DoelService>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<IRanglijstService, RanglijstService>();
builder.Services.AddScoped<IWoordspelService, WoordspelService>();

builder.Services.AddScoped<TeamStatsService>();
builder.Services.AddScoped<BeslissingenService>();
builder.Services.AddScoped<SimulatieService>();
builder.Services.AddScoped<ExtrabeslissingenService>();
builder.Services.AddScoped<TeamBeslissingenService>();

// Identity met rollen
builder.Services.AddAuthorization();

builder.Services.AddIdentityApiEndpoints<User>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<GameflowDb>();

// Beveiliging van het inlog-cookie (zelfde aanpak als in mijn portfolio-backend):
// - HttpOnly: JavaScript kan het cookie niet uitlezen (beschermt tegen XSS)
// - SameSite Lax: andere websites kunnen het cookie niet meesturen bij formulieren (beschermt tegen CSRF)
// - Secure online: het cookie gaat alleen over https
// - Een API stuurt geen gebruikers door naar een inlogpagina, maar geeft 401 (niet ingelogd) of 403 (geen toegang)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

var app = builder.Build();

// Lokaal (Development, ook in Docker Compose) de database meteen bijwerken naar de nieuwste migratie.
// Online doet de deploy-workflow dit met een migratiebundle.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<GameflowDb>().Database.MigrateAsync();
}

// Rollen en het spelbegeleider-account aanmaken
await DbSeeder.SeedAsync(app.Services);

// ===== Middleware =====

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// ===== API-routes =====

// Standaardroutes van Identity
app.MapGroup("/api/auth").MapIdentityApi<User>();

// Eigen routes voor accounts
app.MapControllers();

// Controllers voor het Resort Manager-spel
app.MapControllers();

// Health check: laat zien of de API online draait
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.Run();
