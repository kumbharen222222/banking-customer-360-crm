using System.Text;
using System.Text.Json.Serialization;
using Complaint.API.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();
try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((context, logger) => logger.ReadFrom.Configuration(context.Configuration).WriteTo.Console().Enrich.FromLogContext());
    var connectionString = builder.Configuration.GetConnectionString("ComplaintDatabase");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'ComplaintDatabase' is missing. Configure ConnectionStrings:ComplaintDatabase in appsettings.Development.json, User Secrets, or the ConnectionStrings__ComplaintDatabase environment variable.");
    }

    builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    builder.Services.AddOpenApi();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddProblemDetails();
    builder.Services.AddHealthChecks();
    builder.Services.AddDbContext<ComplaintDbContext>(options =>
        options.UseSqlServer(connectionString, sqlServerOptions => sqlServerOptions.EnableRetryOnFailure()));
    var jwt = builder.Configuration.GetSection("Jwt");
    var signingKey = jwt["SigningKey"] ?? "configure-in-user-secrets";
    if (!string.IsNullOrWhiteSpace(signingKey) && signingKey != "configure-in-user-secrets")
    {
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = jwt["Issuer"],
                ValidateAudience = true, ValidAudience = jwt["Audience"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateLifetime = true, ClockSkew = TimeSpan.Zero
            };
        });
    }
    builder.Services.AddAuthorization();
    var app = builder.Build();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();
    if (app.Environment.IsDevelopment()) { app.MapOpenApi(); app.UseSwagger(); app.UseSwaggerUI(); }
    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health");
    app.MapGet("/api/info", () => new { Service = "Complaint.API", Status = "Available" }).AllowAnonymous();
    app.Run();
}
finally { Log.CloseAndFlush(); }
