using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Complaint.API.Configuration;
using Complaint.API.Data;
using Complaint.API.Interfaces;
using Complaint.API.Middleware;
using Complaint.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();
try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((context, logger) =>
        logger.ReadFrom.Configuration(context.Configuration).WriteTo.Console().Enrich.FromLogContext());

    var connectionString = builder.Configuration.GetConnectionString("ComplaintDatabase");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'ComplaintDatabase' is missing. Configure ConnectionStrings:ComplaintDatabase in appsettings.Development.json, User Secrets, or the ConnectionStrings__ComplaintDatabase environment variable.");
    }

    builder.Services.AddControllers()
        .AddJsonOptions(options =>
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    builder.Services.AddOpenApi();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        var xmlFile = $"{typeof(Program).Assembly.GetName().Name}.xml";
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter a JWT issued for this API."
        });
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
        });
    });
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ComplaintExceptionHandler>();
    builder.Services.AddHealthChecks();
    builder.Services.AddDbContext<ComplaintDbContext>(options => options.UseSqlServer(connectionString));
    builder.Services.AddOptions<CustomerApiOptions>()
        .Bind(builder.Configuration.GetSection(CustomerApiOptions.SectionName))
        .Validate(
            options => options.IsValid,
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
    builder.Services.AddScoped<IComplaintService, ComplaintService>();
    builder.Services.AddOptions<ComplaintSlaOptions>()
        .Bind(builder.Configuration.GetSection(ComplaintSlaOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();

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

    var signingKeyBytes = Encoding.UTF8.GetBytes(signingKey);

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
                IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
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
                        ComplaintRoles.Admin or
                        ComplaintRoles.RelationshipManager or
                        ComplaintRoles.SupportAgent or
                        ComplaintRoles.OperationsOfficer;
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
    builder.Services.AddAuthorization();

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
    app.MapGet("/api/info", () => new { Service = "Complaint.API", Status = "Available" }).AllowAnonymous();
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
