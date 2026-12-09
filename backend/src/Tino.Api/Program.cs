using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Tino.Application;
using Tino.Application.Billing;
using Tino.Infrastructure;
using Tino.Infrastructure.Billing;

var builder = WebApplication.CreateBuilder(args);
if (int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var platformPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{platformPort}");
}
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var hasInvalidProductionOrigin = allowedOrigins.Any(origin =>
    !Uri.TryCreate(origin, UriKind.Absolute, out var parsedOrigin) ||
    parsedOrigin.Scheme != Uri.UriSchemeHttps ||
    parsedOrigin.AbsolutePath != "/" ||
    parsedOrigin.Query.Length > 0 ||
    parsedOrigin.Fragment.Length > 0 ||
    parsedOrigin.UserInfo.Length > 0);
if (!builder.Environment.IsDevelopment() && (allowedOrigins.Length == 0 || hasInvalidProductionOrigin))
{
    throw new InvalidOperationException("Configure Cors:AllowedOrigins with exact HTTPS production frontend origins only before starting the API.");
}
if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));
}

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Tino - African Stories API",
        Version = "v1",
        Description = "Catalogue, account, subscription, payment and entitlement endpoints for The African Imagination Library."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"));
});

var connection = builder.Configuration.GetConnectionString("Tino")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Tino before starting the API.");
builder.Services.AddDbContext<TinoDbContext>(options => options.UseNpgsql(connection, npgsql =>
    npgsql.MigrationsAssembly("Tino.PostgresMigrations")));
builder.Services.AddScoped<IStoryCatalogue, SqlStoryCatalogue>();
builder.Services.AddScoped<IBillingService, StripeBillingService>();

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
})
    .AddEntityFrameworkStores<TinoDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "tino.auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = builder.Environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.None
        : CookieSecurePolicy.Always;
    options.LoginPath = "/api/v1/auth/login";
    options.AccessDeniedPath = "/api/v1/auth/forbidden";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorization();

var app = builder.Build();
app.UseExceptionHandler();
if (allowedOrigins.Length > 0) app.UseCors();

// Cross-origin cookie authentication requires SameSite=None. Require an allowed
// browser Origin on unsafe account/billing requests so another site cannot use
// the signed-in browser as a confused deputy. Stripe webhooks are server-to-server.
app.Use(async (context, next) =>
{
    var method = context.Request.Method;
    var unsafeMethod = HttpMethods.IsPost(method) || HttpMethods.IsPut(method) ||
        HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);
    var path = context.Request.Path;
    var browserMutation = path.StartsWithSegments("/api/v1/auth") ||
        path.StartsWithSegments("/api/v1/admin/bootstrap") ||
        path.StartsWithSegments("/api/v1/checkout") ||
        path.StartsWithSegments("/api/v1/subscriptions");
    var isWebhook = path.StartsWithSegments("/api/v1/webhooks/stripe");

    if (unsafeMethod && browserMutation && !isWebhook)
    {
        var origin = context.Request.Headers.Origin.ToString().TrimEnd('/');
        if (string.IsNullOrEmpty(origin) || !allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Title = "Request origin is not allowed."
            });
            return;
        }
    }

    await next();
});

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Tino API v1"));
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

if (app.Configuration.GetValue("Database:AutoMigrate", false))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<TinoDbContext>();
    await db.Database.MigrateAsync();
}

app.MapControllers();
app.Run();

public partial class Program { }

