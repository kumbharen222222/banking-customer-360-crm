using System.Text;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Customer.API.Exceptions;
using Customer.API.Interfaces;
using Customer.API.Middleware;
using Customer.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Customer.API.Data;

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
    var connectionString = builder.Configuration.GetConnectionString("CustomerDatabase");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("ConnectionStrings:CustomerDatabase must be configured.");
    }

    builder.Services.AddDbContext<CustomerDbContext>(options => options.UseSqlServer(connectionString));
    var jwt = builder.Configuration.GetSection("Jwt");
    var issuer = jwt["Issuer"];
    var audience = jwt["Audience"];
    var signingKey = jwt["SigningKey"];
    if (string.IsNullOrWhiteSpace(issuer) ||
        string.IsNullOrWhiteSpace(audience) ||
        string.IsNullOrWhiteSpace(signingKey))
    {
        throw new InvalidOperationException(
            "Jwt:Issuer, Jwt:Audience, and Jwt:SigningKey must be configured.");
    }

    if (Encoding.UTF8.GetByteCount(signingKey) < 32)
    {
        throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 UTF-8 bytes.");
    }

    if (!int.TryParse(jwt["ExpirationMinutes"], NumberStyles.None, CultureInfo.InvariantCulture, out var expirationMinutes) ||
        expirationMinutes <= 0)
    {
        throw new InvalidOperationException("Jwt:ExpirationMinutes must be a positive integer.");
    }

    var identityBaseUrl = builder.Configuration["Identity:BaseUrl"];
    if (!Uri.TryCreate(identityBaseUrl, UriKind.Absolute, out var identityUri) ||
        identityUri.Scheme is not ("http" or "https"))
    {
        throw new InvalidOperationException("Identity:BaseUrl must be an absolute HTTP or HTTPS URL.");
    }

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                RequireSignedTokens = true,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.Zero
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    var principal = context.Principal;
                    var employeeId = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    var role = principal?.FindFirst(ClaimTypes.Role)?.Value;
                    var tokenVersion = principal?.FindFirst("tokenVersion")?.Value;
                    var validEmployee = Guid.TryParse(employeeId, out var parsedId) && parsedId != Guid.Empty;
                    var validRole = role is "Admin" or "RelationshipManager" or "SupportAgent" or "OperationsOfficer";
                    var validVersion = int.TryParse(
                        tokenVersion,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out var parsedVersion) && parsedVersion >= 0;
                    if (!validEmployee || !validRole || !validVersion)
                    {
                        context.Fail("The employee token claims are invalid.");
                    }

                    return Task.CompletedTask;
                }
            };
        });
    builder.Services.AddAuthorization(options =>
    {
        var allEmployeeRoles = new[]
        {
            "Admin",
            "RelationshipManager",
            "SupportAgent",
            "OperationsOfficer"
        };
        options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
        options.AddPolicy("CustomerRead", policy => policy.RequireRole(allEmployeeRoles));
        options.AddPolicy("CustomerWrite", policy => policy.RequireRole(allEmployeeRoles));
        options.AddPolicy(
            "CustomerStatusManagement",
            policy => policy.RequireRole("Admin", "OperationsOfficer"));
    });

    builder.Services.AddScoped<ICustomerService, CustomerService>();
    builder.Services.AddScoped<ICustomerAddressService, CustomerAddressService>();
    builder.Services.AddScoped<ICustomerRelationshipService, CustomerRelationshipService>();
    builder.Services.AddHttpClient<IRelationshipManagerValidator, IdentityRelationshipManagerValidator>(client =>
    {
        var baseAddress = identityUri.ToString().TrimEnd('/') + "/";
        client.BaseAddress = new Uri(baseAddress);
        client.Timeout = TimeSpan.FromSeconds(5);
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false
    });
    var app = builder.Build();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health");
    app.MapGet("/api/info", () => new { Service = "Customer.API", Status = "Available" }).AllowAnonymous();
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
