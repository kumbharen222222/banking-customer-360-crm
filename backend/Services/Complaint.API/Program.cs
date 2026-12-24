using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Complaint.API.Configuration;
using Complaint.API.Data;
using Complaint.API.Interfaces;
using Complaint.API.Middleware;
using Complaint.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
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
    builder.Services.AddDbContext<ComplaintDbContext>(options => options.UseSqlite(connectionString));
    builder.Services.AddScoped<IComplaintService, ComplaintService>();
    builder.Services.AddOptions<ComplaintSlaOptions>()
        .Bind(builder.Configuration.GetSection(ComplaintSlaOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    var jwt = builder.Configuration.GetSection("Jwt");
    var signingKey = jwt["SigningKey"];
    var hasSigningKey = !string.IsNullOrWhiteSpace(signingKey);
    var signingKeyBytes = hasSigningKey
        ? Encoding.UTF8.GetBytes(signingKey!)
        : RandomNumberGenerator.GetBytes(32);
    if (!hasSigningKey)
    {
        Log.Warning("JWT signing key is not configured. Complaint routes will reject all bearer tokens.");
    }

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt["Issuer"],
                ValidateAudience = true,
                ValidAudience = jwt["Audience"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                RoleClaimType = jwt["RoleClaimType"] ?? "role",
                NameClaimType = "sub"
            };
            if (!hasSigningKey)
            {
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (context.Request.Headers.Authorization.Count > 0)
                        {
                            context.Fail("JWT signing key is not configured.");
                        }

                        return Task.CompletedTask;
                    }
                };
            }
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
