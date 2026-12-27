using System.Net;
using System.Text;
using System.Text.Json.Serialization;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Identity.API.Data;
using Identity.API.Exceptions;
using Identity.API.Interfaces;
using Identity.API.Services;
using Identity.API.Data.Seed;
using Identity.API.Models.Settings;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((context, logger) => logger
        .ReadFrom.Configuration(context.Configuration)
        .WriteTo.Console()
        .Enrich.FromLogContext());

    builder.Services.AddControllers().AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    builder.Services.AddOpenApi();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddHealthChecks();
    builder.Services.AddDbContext<IdentityDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("IdentityDatabase")));

    builder.Services.AddOptions<JwtSettings>()
        .Bind(builder.Configuration.GetSection(JwtSettings.SectionName))
        .Validate(settings =>
                !string.IsNullOrWhiteSpace(settings.Issuer) &&
                !string.IsNullOrWhiteSpace(settings.Audience) &&
                !string.IsNullOrWhiteSpace(settings.SigningKey) &&
                Encoding.UTF8.GetByteCount(settings.SigningKey) >= 32 &&
                settings.ExpirationMinutes > 0,
            "JWT issuer, audience, a signing key of at least 32 bytes, and a positive expiration are required.")
        .ValidateOnStart();

    var jwtSettings = builder.Configuration
        .GetSection(JwtSettings.SectionName)
        .Get<JwtSettings>() ?? new JwtSettings();
    if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) ||
        string.IsNullOrWhiteSpace(jwtSettings.Audience) ||
        string.IsNullOrWhiteSpace(jwtSettings.SigningKey) ||
        Encoding.UTF8.GetByteCount(jwtSettings.SigningKey) < 32 ||
        jwtSettings.ExpirationMinutes <= 0)
    {
        throw new InvalidOperationException(
            "JWT configuration is incomplete. Configure issuer, audience, a 32-byte signing key, and a positive token expiration.");
    }

    var trustedProxyAddresses = new List<IPAddress>();
    foreach (var proxy in builder.Configuration
        .GetSection("ForwardedHeaders:KnownProxies")
        .Get<string[]>() ?? [])
    {
        if (!IPAddress.TryParse(proxy, out var ip))
        {
            throw new InvalidOperationException(
                $"Invalid IP address '{proxy}' in ForwardedHeaders:KnownProxies.");
        }

        trustedProxyAddresses.Add(ip);
    }

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var ip in trustedProxyAddresses)
        {
            options.KnownProxies.Add(ip);
        }
    });

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireSignedTokens = true,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var idValue = principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                var versionValue = principal?.FindFirstValue("tokenVersion");
                var roleValue = principal?.FindFirstValue(ClaimTypes.Role)
                    ?? principal?.FindFirstValue("role");

                if (!Guid.TryParse(idValue, out var employeeId) ||
                    !int.TryParse(versionValue, NumberStyles.None, CultureInfo.InvariantCulture, out var tokenVersion) ||
                    string.IsNullOrWhiteSpace(roleValue))
                {
                    context.Fail("Invalid or revoked access token.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<IdentityDbContext>();
                var employee = await db.Employees
                    .AsNoTracking()
                    .Where(e => e.Id == employeeId)
                    .Select(e => new { e.IsActive, e.Role, e.TokenVersion })
                    .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                if (employee is null ||
                    !employee.IsActive ||
                    employee.TokenVersion != tokenVersion ||
                    !string.Equals(employee.Role.ToString(), roleValue, StringComparison.Ordinal))
                {
                    context.Fail("Invalid or revoked access token.");
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication is required or the access token is invalid.")
                    .ExecuteAsync(context.HttpContext);
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "You are not authorized to perform this operation.")
                    .ExecuteAsync(context.HttpContext);
            }
        };
    });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
        options.AddPolicy("CustomerManagement", policy =>
            policy.RequireRole("Admin", "RelationshipManager"));
        options.AddPolicy("ComplaintManagement", policy =>
            policy.RequireRole("Admin", "SupportAgent"));
        options.AddPolicy("OperationsManagement", policy =>
            policy.RequireRole("Admin", "OperationsOfficer"));
    });

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("login", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        options.OnRejected = async (context, cancellationToken) =>
        {
            await Results.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: "Too many login attempts. Try again later.")
                .ExecuteAsync(context.HttpContext);
        };
    });

    builder.Services.AddScoped<IPasswordService, PasswordService>();
    builder.Services.AddScoped<AdminSeeder>();
    builder.Services.AddScoped<ITokenService, TokenService>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IEmployeeService, EmployeeService>();

    var app = builder.Build();
    app.UseForwardedHeaders();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseSwagger();
        app.UseSwaggerUI();

        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<AdminSeeder>();
        await seeder.SeedAsync(app.Lifetime.ApplicationStopping);
    }
    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health");
    app.MapGet("/api/info", () => new { Service = "Identity.API", Status = "Available" })
        .AllowAnonymous();
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
