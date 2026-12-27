using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using ServiceRequest.API.Configuration;
using ServiceRequest.API.Data;
using ServiceRequest.API.Interfaces;
using ServiceRequest.API.Middleware;
using ServiceRequest.API.Services;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((context, logger) => logger
        .ReadFrom.Configuration(context.Configuration)
        .WriteTo.Console()
        .Enrich.FromLogContext());
    builder.Services.AddControllers().AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
    builder.Services.AddOpenApi();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ServiceRequestExceptionHandler>();
    builder.Services.AddHealthChecks();

    var connectionString = builder.Configuration.GetConnectionString("ServiceRequestDatabase");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "ConnectionStrings:ServiceRequestDatabase must be configured.");
    }

    builder.Services.AddDbContext<ServiceRequestDbContext>(options =>
        options.UseSqlServer(connectionString));

    var jwt = builder.Configuration.GetSection("Jwt");
    var issuer = jwt["Issuer"];
    var audience = jwt["Audience"];
    var signingKey = jwt["SigningKey"];
    if (string.IsNullOrWhiteSpace(issuer) ||
        string.IsNullOrWhiteSpace(audience) ||
        string.IsNullOrWhiteSpace(signingKey) ||
        string.Equals(signingKey.Trim(), "configure-in-user-secrets", StringComparison.OrdinalIgnoreCase))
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
                    var employeeId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    var role = principal?.FindFirstValue(ClaimTypes.Role);
                    var tokenVersion = principal?.FindFirstValue("tokenVersion");
                    var validEmployee = Guid.TryParse(employeeId, out var parsedId) && parsedId != Guid.Empty;
                    var validRole = role is
                        ServiceRequestRoles.Admin or
                        ServiceRequestRoles.RelationshipManager or
                        ServiceRequestRoles.SupportAgent or
                        ServiceRequestRoles.OperationsOfficer;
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
        options.AddPolicy(ServiceRequestRoles.AllEmployeesPolicy, policy =>
            policy.RequireRole(ServiceRequestRoles.All));
        options.AddPolicy(ServiceRequestRoles.OperationsOrAdminPolicy, policy =>
            policy.RequireRole(ServiceRequestRoles.OperationsOrAdmin));
    });

    builder.Services.AddScoped<IServiceRequestService, ServiceRequestService>();
    builder.Services.AddScoped<IApprovalService, ApprovalService>();
    builder.Services.AddScoped<ICommunicationService, CommunicationService>();
    builder.Services.AddOptions<CustomerApiOptions>()
        .Bind(builder.Configuration.GetSection(CustomerApiOptions.SectionName))
        .Validate(options => options.IsValid,
            "CustomerApi:BaseUrl must be an absolute HTTP or HTTPS origin without credentials, path, query, or fragment.")
        .ValidateOnStart();
    builder.Services.AddHttpClient<ICustomerApiClient, CustomerApiClient>((services, client) =>
    {
        var options = services.GetRequiredService<IOptions<CustomerApiOptions>>().Value;
        client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(CustomerApiClient.TimeoutSeconds);
        client.MaxResponseContentBufferSize = 128 * 1024;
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
    app.MapGet("/api/info", () => new { Service = "ServiceRequest.API", Status = "Available" })
        .AllowAnonymous();
    app.Run();
}
finally { Log.CloseAndFlush(); }
