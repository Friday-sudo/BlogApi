using System.Text;
using BlogApi.Auth;
using BlogApi.Data;
using BlogApi.Extensions;
using BlogApi.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using CentralAnalytics.SDK.Extensions;



var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("BlogDb")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:BlogDb.");


builder.Services.AddDbContext<BlogDbContext>((serviceProvider, options) =>
{
    options.UseSqlServer(connectionString);

    options.AddCentralAnalyticsAuditing(serviceProvider);
});

var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
var jwtSettings = jwtSection.Get<JwtSettings>()
    ?? throw new InvalidOperationException("Missing Jwt configuration section.");

if (string.IsNullOrWhiteSpace(jwtSettings.Key) || jwtSettings.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be configured and at least 32 characters long.");

builder.Services.Configure<JwtSettings>(jwtSection);
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IPasswordHasher<UserEntity>, PasswordHasher<UserEntity>>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

 builder.Services.AddCentralAnalyticsLogging(opt =>
 {
     opt.ConnectionString = connectionString;
     opt.ApplicationName = "BlogApi";
     opt.Environment = builder.Environment.EnvironmentName;
     opt.SchemaName = "analytics";
 });

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your JWT access token."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();
    await dbContext.Database.MigrateAsync();

    var bootstrapUsername = builder.Configuration["Auth:BootstrapUsername"]?.Trim();
    var bootstrapPassword = builder.Configuration["Auth:BootstrapPassword"];
    if (string.IsNullOrWhiteSpace(bootstrapUsername) != string.IsNullOrWhiteSpace(bootstrapPassword))
        throw new InvalidOperationException("Configure both Auth:BootstrapUsername and Auth:BootstrapPassword to create the initial user.");

    if (!string.IsNullOrWhiteSpace(bootstrapUsername) && !string.IsNullOrWhiteSpace(bootstrapPassword))
    {
        var normalizedUsername = bootstrapUsername.ToUpperInvariant();
        var bootstrapRole = builder.Configuration["Auth:BootstrapRole"] ?? "Admin";
        var user = await dbContext.Users.SingleOrDefaultAsync(
            existing => existing.NormalizedUsername == normalizedUsername);
        if (user is null)
        {
            user = new UserEntity
            {
                Id = Guid.NewGuid(),
                Username = bootstrapUsername,
                NormalizedUsername = normalizedUsername,
                Role = bootstrapRole,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserEntity>>();
            user.PasswordHash = passwordHasher.HashPassword(user, bootstrapPassword);
            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync();
        }
        else if (!string.Equals(user.Role, bootstrapRole, StringComparison.Ordinal))
        {
            user.Role = bootstrapRole;
            await dbContext.SaveChangesAsync();
        }
    }
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();
app.MapCentralAnalyticsEndpoints();

app.MapApiInfo();

app.MapGet("/health", () => Results.Ok(new { status = "ok", utc = DateTimeOffset.UtcNow }));

app.MapControllers();

app.Run();
