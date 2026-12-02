using EfPractices.Data;
using EfPractices.Data.Interceptors;
using EfPractices.Web.Auth;
using EfPractices.Web.Endpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Relative SQLite files live next to the web project, whoever starts the app (dotnet run, dotnet ef, IDE).
foreach (var name in new[] { "Bookstore", "Auth" })
{
    if (builder.Configuration["Database:Provider"] is null or "Sqlite" || name == "Auth")
        builder.Configuration[$"ConnectionStrings:{name}"] = DataServiceCollectionExtensions.ResolveSqlitePath(
            builder.Configuration.GetConnectionString(name)!, builder.Environment.ContentRootPath);
}

// ── Practice 41: EF Core + DI ─────────────────────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();         // registered BEFORE AddAppData (TryAdd)
builder.Services.AddAppData(builder.Configuration);                   // AppDbContext (scoped) + interceptors
builder.Services.AddDbContext<AuthDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Auth")));  // migrations stay in THIS assembly

// ── Practice 48: Data Protection, key ring persisted with EF ─────────────
builder.Services.AddDataProtection()
    .SetApplicationName("EfPractices")                                // same name => apps can share protected data
    .PersistKeysToDbContext<AuthDbContext>();                          // production: also ProtectKeysWith...(cert / Key Vault)

// ── Practice 46/47: ASP.NET Core Identity on EF Core ─────────────────────
builder.Services
    .AddDefaultIdentity<ApplicationUser>(o =>
    {
        o.SignIn.RequireConfirmedAccount = false;                     // demo: no email sender configured
        o.Password.RequiredLength = 8;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AuthDbContext>();

builder.Services.Configure<PasswordHasherOptions>(o => o.IterationCount = 100_000);   // PBKDF2 work factor (default since .NET 7)

// ── Practice 49: JWT bearer for the API (cookies stay the default for Razor Pages) ──
var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
if (jwt.SigningKey.Length < 32)
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters. Use `dotnet user-secrets set \"Jwt:SigningKey\" \"...\"`.");
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
builder.Services.AddScoped<TokenService>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddAuthentication()
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = TokenService.CreateSigningKey(jwt.SigningKey),
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Api", p => p.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme).RequireAuthenticatedUser())
    .AddPolicy("ApiAdmin", p => p.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme).RequireRole(IdentitySeeder.AdminRole))
    .AddPolicy("Admin", p => p.RequireRole(IdentitySeeder.AdminRole));

// Practice 43: accept/return enums as strings ("Fantasy") in the JSON API
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/Admin", "Admin");
    o.Conventions.AuthorizeFolder("/Security");
});

// ── Practice 45: health checks that open a DB connection ────────────────
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("bookstore-db")
    .AddDbContextCheck<AuthDbContext>("auth-db");

if (builder.Environment.IsDevelopment())
    builder.Services.AddDatabaseDeveloperPageExceptionFilter();       // friendly "apply migrations" error page

var app = builder.Build();
// NOTE: `dotnet ef` builds the host and stops right here, so nothing below runs at design time.

// ── Practice 23/41: apply migrations at startup (dev convenience, see docs for production) ──
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
    await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapHealthChecks("/health");
app.MapBooksApi();     // Practice 43
app.MapAuthApi();      // Practice 49

app.Run();

public partial class Program;   // for WebApplicationFactory<Program> in tests (Practice 44)
