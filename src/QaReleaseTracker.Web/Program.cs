using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using QaReleaseTracker.Application;
using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Infrastructure;
using QaReleaseTracker.Infrastructure.Persistence;
using QaReleaseTracker.Web.Middleware;
using QaReleaseTracker.Web.Storage;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.LogoutPath = "/Logout";
        options.AccessDeniedPath = "/Login";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.Name = "QaReleaseTracker.Auth";
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Login");
    options.Conventions.AllowAnonymousToPage("/Register");
    options.Conventions.AllowAnonymousToPage("/Error");
});
builder.Services.AddOpenApi();
builder.Services.AddSingleton<DefectFileStore>();
builder.Services.AddScoped<DefectAttachmentUploader>();
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 32 * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 32 * 1024 * 1024;
});

var app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<ApiKeyMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api")
        && context.User.Identity?.IsAuthenticated != true)
    {
        var expected = context.RequestServices.GetRequiredService<IConfiguration>()["ApiKey"];
        var provided = context.Request.Headers[ApiKeyMiddleware.HeaderName].FirstOrDefault();
        if (ApiKeyMiddleware.IsValidApiKey(provided, expected))
        {
            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "api-key"),
                new Claim(ClaimTypes.Name, "API client")
            ], "ApiKey");
            context.User = new ClaimsPrincipal(identity);
        }
    }

    await next();
});
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapRazorPages();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var bootstrapper = scope.ServiceProvider.GetRequiredService<DatabaseBootstrapper>();
    var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
    var schemaPath = ResolveSqlPath(app.Environment, "schema.sql");
    var seedPath = ResolveSqlPath(app.Environment, "seed.sql");

    try
    {
        await bootstrapper.InitializeAsync(schemaPath, seedPath);
        await auth.EnsureSeedUsersAsync();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
        logger.LogError(ex, "Database initialization failed. Check MySQL and the connection string.");
        throw;
    }

    await db.Database.CanConnectAsync();
}

app.Run();

static string ResolveSqlPath(IWebHostEnvironment environment, string fileName)
{
    var candidates = new[]
    {
        Path.Combine(environment.ContentRootPath, "database", fileName),
        Path.Combine(environment.ContentRootPath, "..", "..", "database", fileName),
        Path.Combine(AppContext.BaseDirectory, "database", fileName)
    };

    return candidates.Select(Path.GetFullPath).FirstOrDefault(File.Exists)
        ?? throw new FileNotFoundException($"Could not find {fileName}.");
}
