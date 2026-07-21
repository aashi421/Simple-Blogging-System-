using System;
using System.IO;
using System.Text;
using BloggingSystem.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Register generic JSON Storage Service as Singleton (to share locking across scoped services)
builder.Services.AddSingleton<IJsonStorageService, JsonStorageService>();

// Register business logic services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IBlogService, BlogService>();

// Configure JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var jwtSettings = builder.Configuration.GetSection("Jwt");
    string secretKey = jwtSettings["Key"] ?? "SuperSecretBloggingSystemKey12345678";
    string issuer = jwtSettings["Issuer"] ?? "BloggingSystem";
    string audience = jwtSettings["Audience"] ?? "BloggingSystem";

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

// Configure OpenAPI (Swagger)
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Enable Static Files Serving (Serves frontend pages from wwwroot)
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

// Seed data on startup
using (var scope = app.Services.CreateScope())
{
    var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
    var categoryService = scope.ServiceProvider.GetRequiredService<ICategoryService>();
    var blogService = scope.ServiceProvider.GetRequiredService<IBlogService>();
    var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();

    await authService.SeedAdminAsync();
    await categoryService.SeedCategoriesAsync();
    await blogService.SeedBlogsAsync();

    // Create seed vector graphics in wwwroot/uploads
    string rootDir = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
    CreateSeedImages(rootDir);
}

app.MapControllers();

app.Run();

// Helper to write default vector graphics (SVGs) for seed blogs so they don't look blank
void CreateSeedImages(string webRootPath)
{
    string uploadsDir = Path.Combine(webRootPath, "uploads");
    if (!Directory.Exists(uploadsDir))
    {
        Directory.CreateDirectory(uploadsDir);
    }

    string aspnetSvg = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 800 450"">
        <defs>
            <linearGradient id=""g1"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
                <stop offset=""0%"" stop-color=""#512bd4"" />
                <stop offset=""100%"" stop-color=""#240b82"" />
            </linearGradient>
        </defs>
        <rect width=""100%"" height=""100%"" fill=""url(#g1)"" />
        <text x=""50%"" y=""45%"" font-family=""'Segoe UI', Roboto, sans-serif"" font-size=""48"" font-weight=""bold"" fill=""#ffffff"" text-anchor=""middle"">ASP.NET Core Web API</text>
        <text x=""50%"" y=""60%"" font-family=""'Segoe UI', Roboto, sans-serif"" font-size=""24"" fill=""#cbd5e1"" text-anchor=""middle"">Building High-Performance Backend REST APIs</text>
        <circle cx=""100"" cy=""100"" r=""80"" fill=""#ffffff"" opacity=""0.05"" />
        <circle cx=""700"" cy=""350"" r=""120"" fill=""#ffffff"" opacity=""0.05"" />
    </svg>";

    string cssSvg = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 800 450"">
        <defs>
            <linearGradient id=""g2"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
                <stop offset=""0%"" stop-color=""#2563eb"" />
                <stop offset=""100%"" stop-color=""#0f172a"" />
            </linearGradient>
        </defs>
        <rect width=""100%"" height=""100%"" fill=""url(#g2)"" />
        <text x=""50%"" y=""45%"" font-family=""'Segoe UI', Roboto, sans-serif"" font-size=""48"" font-weight=""bold"" fill=""#ffffff"" text-anchor=""middle"">Modern CSS Grid &amp; Flexbox</text>
        <text x=""50%"" y=""60%"" font-family=""'Segoe UI', Roboto, sans-serif"" font-size=""24"" fill=""#93c5fd"" text-anchor=""middle"">Responsive layouts without frameworks</text>
        <rect x=""350"" y=""280"" width=""100"" height=""60"" rx=""8"" fill=""#3b82f6"" opacity=""0.8"" />
        <rect x=""230"" y=""280"" width=""100"" height=""60"" rx=""8"" fill=""#60a5fa"" opacity=""0.8"" />
        <rect x=""470"" y=""280"" width=""100"" height=""60"" rx=""8"" fill=""#1d4ed8"" opacity=""0.8"" />
    </svg>";

    string lifestyleSvg = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 800 450"">
        <defs>
            <linearGradient id=""g3"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
                <stop offset=""0%"" stop-color=""#10b981"" />
                <stop offset=""100%"" stop-color=""#047857"" />
            </linearGradient>
        </defs>
        <rect width=""100%"" height=""100%"" fill=""url(#g3)"" />
        <text x=""50%"" y=""45%"" font-family=""'Segoe UI', Roboto, sans-serif"" font-size=""48"" font-weight=""bold"" fill=""#ffffff"" text-anchor=""middle"">Work-Life Balance Tips</text>
        <text x=""50%"" y=""60%"" font-family=""'Segoe UI', Roboto, sans-serif"" font-size=""24"" fill=""#a7f3d0"" text-anchor=""middle"">10 Tips for Health &amp; Long-Term Focus</text>
        <circle cx=""400"" cy=""225"" r=""200"" stroke=""#ffffff"" stroke-width=""2"" fill=""none"" opacity=""0.1"" />
    </svg>";

    string defaultSvg = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 800 450"">
        <rect width=""100%"" height=""100%"" fill=""#1e293b"" />
        <text x=""50%"" y=""50%"" font-family=""sans-serif"" font-size=""32"" fill=""#64748b"" text-anchor=""middle"">No Cover Image</text>
    </svg>";

    // Write files to disk if they do not exist
    if (!File.Exists(Path.Combine(uploadsDir, "seed-aspnet.svg")))
        File.WriteAllText(Path.Combine(uploadsDir, "seed-aspnet.svg"), aspnetSvg);
    if (!File.Exists(Path.Combine(uploadsDir, "seed-css.svg")))
        File.WriteAllText(Path.Combine(uploadsDir, "seed-css.svg"), cssSvg);
    if (!File.Exists(Path.Combine(uploadsDir, "seed-lifestyle.svg")))
        File.WriteAllText(Path.Combine(uploadsDir, "seed-lifestyle.svg"), lifestyleSvg);
    if (!File.Exists(Path.Combine(uploadsDir, "default-blog.svg")))
        File.WriteAllText(Path.Combine(uploadsDir, "default-blog.svg"), defaultSvg);
}
