
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SmartHR.API.Data;
using SmartHR.API.Models;
using SmartHR.API.Services;
using System.Security.Claims;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddProblemDetails();
builder.Services.AddScoped<AuthTokenService>();

// CORS Configuration - Local Angular + Vercel Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularClient", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:4200",
                "https://smart-hr-employee-management.vercel.app"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// MySQL Database Connection
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "MySQL connection string is missing.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(
        connectionString,
        mysqlOptions =>
            mysqlOptions.MigrationsHistoryTable("__efmigrationshistory")
    ));

// JWT Configuration
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key is missing.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT Issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT Audience is missing.");

// JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;

    options.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,

        IssuerSigningKey = new SymmetricSecurityKey(
            Convert.FromBase64String(jwtKey)),

        RoleClaimType = ClaimTypes.Role,
        NameClaimType = ClaimTypes.Name,

        ClockSkew = TimeSpan.Zero
    };

    // Database-backed token validation: the account must still exist, still
    // be active, and the token's TokenVersion must match the account's
    // current value. This revokes previously issued tokens immediately
    // after deactivation, password reset, or a self-service password
    // change. It also publishes the mandatory-password gate flag for the
    // middleware below.
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var adminIdValue =
                context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            var tokenVersionValue =
                context.Principal?.FindFirstValue(
                    AuthTokenService.TokenVersionClaimType);

            if (!int.TryParse(adminIdValue, out var adminId) ||
                !int.TryParse(tokenVersionValue, out var tokenVersion))
            {
                context.Fail("Invalid token.");
                return;
            }

            var db = context.HttpContext.RequestServices
                .GetRequiredService<AppDbContext>();

            var admin = await db.Admins
                .AsNoTracking()
                .Where(a => a.AdminId == adminId)
                .Select(a => new { a.IsActive, a.TokenVersion, a.MustChangePassword })
                .FirstOrDefaultAsync();

            if (admin is null || !admin.IsActive)
            {
                context.Fail("Account is unavailable.");
                return;
            }

            if (admin.TokenVersion != tokenVersion)
            {
                context.Fail("This session has been revoked.");
                return;
            }

            context.HttpContext.Items["SmarthrAdminId"] = adminId;
            context.HttpContext.Items["SmarthrMustChangePassword"] =
                admin.MustChangePassword;
        }
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdminOnly", policy =>
        policy.RequireRole(Roles.SuperAdmin));

    options.AddPolicy("HrOnly", policy =>
        policy.RequireRole(Roles.Hr));
});

// Swagger with JWT Bearer Authentication
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Description = "Enter your JWT token here.",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseDeveloperExceptionPage();
}
else
{
    // Uniform ProblemDetails responses; no stack traces in production.
    app.UseExceptionHandler();
}

// CORS must run before Authentication and Authorization
app.UseCors("AllowAngularClient");

app.UseAuthentication();

// Temporary-password gate: accounts flagged with MustChangePassword may
// only call the password-change and profile endpoints until the flag is
// cleared. Enforced here (after authentication) so it covers every
// controller regardless of its authorization policy.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true &&
        context.Items["SmarthrMustChangePassword"] is true)
    {
        var path = context.Request.Path;
        var allowed =
            path == "/api/Auth/change-password" ||
            path == "/api/Auth/me";

        if (!allowed)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsJsonAsync(new
            {
                message = "You must change your temporary password before accessing the application.",
                mustChangePassword = true
            });
            return;
        }
    }

    await next();
});

app.UseAuthorization();

app.MapControllers();

// Create default admin if it does not exist
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await AdminSeeder.SeedAdminAsync(
        context,
        app.Configuration);
}

app.Run();
