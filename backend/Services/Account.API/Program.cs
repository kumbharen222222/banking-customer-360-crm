using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Account.API.Data;
using Account.API.Configuration;
using Account.API.Interfaces;
using Account.API.Middleware;
using Account.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();
try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, logger) =>
        logger.ReadFrom.Configuration(context.Configuration)
              .WriteTo.Console()
              .Enrich.FromLogContext());

    builder.Services.AddControllers()
        .AddJsonOptions(options =>
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    builder.Services.AddOpenApi();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT token."
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
    });
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<AccountExceptionHandler>();
    builder.Services.AddHealthChecks();

    builder.Services.AddDbContext<AccountDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("AccountDatabase")));

    builder.Services.AddScoped<IAccountService, AccountService>();
    builder.Services.AddScoped<ITransactionService, TransactionService>();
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

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAngular", policy =>
            policy.WithOrigins("http://localhost:4200")
                  .AllowAnyHeader()
                  .AllowAnyMethod());
    });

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

    builder.Services.AddAuthorization();

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AccountDbContext>();
        await DbSeeder.SeedAsync(db);
    }

    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseCors("AllowAngular");
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");
    app.MapGet("/api/info", () => new { Service = "Account.API", Status = "Available" }).AllowAnonymous();

    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
