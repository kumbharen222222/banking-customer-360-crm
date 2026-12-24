using System.Text;
using System.Text.Json;
using Banking.ApiGateway.Configuration;
using Banking.ApiGateway.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Yarp.ReverseProxy.Forwarder;
using Yarp.ReverseProxy.Model;
using Yarp.ReverseProxy.Transforms;

const string CorsPolicyName = "AngularFrontend";
const string AuthenticatedEmployeePolicy = "AuthenticatedEmployee";

string[] untrustedIdentityHeaders =
[
    "X-Employee-Id",
    "X-Employee-Code",
    "X-Employee-Role",
    "X-User-Id",
    "X-User-Role",
    "X-Roles",
    "X-Authenticated-User",
    "X-Identity-Id",
    "X-Auth-User",
    "X-Forwarded-User",
    "X-Forwarded-Role",
    "X-Forwarded-Roles"
];

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, logger) =>
        logger.ReadFrom.Configuration(context.Configuration)
              .Enrich.FromLogContext());

    var jwtOptions = builder.Configuration
        .GetSection(JwtOptions.SectionName)
        .Get<JwtOptions>() ?? new JwtOptions();
    jwtOptions.Validate();

    builder.Services.AddProblemDetails(options =>
    {
        options.CustomizeProblemDetails = context =>
        {
            context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier;
        };
    });

    builder.Services.AddHealthChecks();

    var allowedOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>() ?? [];

    if (allowedOrigins.Length == 0 ||
        allowedOrigins.Any(origin => string.IsNullOrWhiteSpace(origin) || origin.Trim() == "*"))
    {
        throw new InvalidOperationException(
            "Cors:AllowedOrigins must contain explicit origin URLs and must not include '*'.");
    }

    builder.Services.AddCors(options =>
    {
        options.AddPolicy(CorsPolicyName, policy =>
            policy.WithOrigins(allowedOrigins)
                  .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                  .WithHeaders("Authorization", "Content-Type", "Accept", CorrelationIdMiddleware.HeaderName, "X-Requested-With")
                  .WithExposedHeaders(CorrelationIdMiddleware.HeaderName));
    });

    var signingKeyBytes = Encoding.UTF8.GetBytes(jwtOptions.SigningKey);

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtOptions.Audience,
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
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    if (context.Response.HasStarted)
                    {
                        return;
                    }

                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await Results.Problem(
                        statusCode: StatusCodes.Status401Unauthorized,
                        title: "Authentication is required or the access token is invalid.",
                        extensions: new Dictionary<string, object?>
                        {
                            ["correlationId"] = context.HttpContext.TraceIdentifier
                        })
                        .ExecuteAsync(context.HttpContext);
                },
                OnForbidden = async context =>
                {
                    if (context.Response.HasStarted)
                    {
                        return;
                    }

                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await Results.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "You are not authorized to access this resource.",
                        extensions: new Dictionary<string, object?>
                        {
                            ["correlationId"] = context.HttpContext.TraceIdentifier
                        })
                        .ExecuteAsync(context.HttpContext);
                }
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy(AuthenticatedEmployeePolicy, policy =>
            policy.RequireAuthenticatedUser());
    });

    builder.Services
        .AddReverseProxy()
        .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
        .AddTransforms(builderContext =>
        {
            builderContext.AddRequestTransform(transformContext =>
            {
                foreach (var header in untrustedIdentityHeaders)
                {
                    transformContext.ProxyRequest.Headers.Remove(header);
                }

                transformContext.ProxyRequest.Headers.Remove(CorrelationIdMiddleware.HeaderName);
                transformContext.ProxyRequest.Headers.TryAddWithoutValidation(
                    CorrelationIdMiddleware.HeaderName,
                    transformContext.HttpContext.TraceIdentifier);

                return ValueTask.CompletedTask;
            });
        });

    var app = builder.Build();

    app.UseMiddleware<CorrelationIdMiddleware>();

    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("CorrelationId", httpContext.TraceIdentifier);
            var proxyFeature = httpContext.Features.Get<IReverseProxyFeature>();
            if (proxyFeature?.Route?.Config.ClusterId is { Length: > 0 } clusterId)
            {
                diagnosticContext.Set("ProxyClusterId", clusterId);
            }
        };
    });

    app.UseExceptionHandler(exceptionApp =>
    {
        exceptionApp.Run(async context =>
        {
            if (context.Response.HasStarted)
            {
                return;
            }

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "An unexpected gateway error occurred.",
                extensions: new Dictionary<string, object?>
                {
                    ["correlationId"] = context.TraceIdentifier
                })
                .ExecuteAsync(context);
        });
    });

    app.UseRouting();
    app.UseCors(CorsPolicyName);
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json";
            var payload = new
            {
                service = "Banking.ApiGateway",
                status = report.Status == HealthStatus.Healthy ? "Healthy" : report.Status.ToString(),
                timestampUtc = DateTime.UtcNow
            };
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
        }
    }).AllowAnonymous();

    app.MapGet("/gateway/info", () => new
    {
        service = "Banking.ApiGateway",
        status = "Available"
    }).AllowAnonymous();

    app.MapReverseProxy(proxyPipeline =>
    {
        proxyPipeline.Use(async (context, next) =>
        {
            await next();

            var errorFeature = context.Features.Get<IForwarderErrorFeature>();
            if (errorFeature is null || context.Response.HasStarted)
            {
                return;
            }

            if (errorFeature.Error == ForwarderError.RequestCanceled &&
                context.RequestAborted.IsCancellationRequested)
            {
                return;
            }

            var isTimeout = errorFeature.Error == ForwarderError.RequestTimedOut;
            var statusCode = isTimeout
                ? StatusCodes.Status504GatewayTimeout
                : StatusCodes.Status502BadGateway;
            var title = isTimeout
                ? "The downstream service timed out."
                : "The downstream service is currently unavailable.";

            context.Response.StatusCode = statusCode;
            await Results.Problem(
                statusCode: statusCode,
                title: title,
                extensions: new Dictionary<string, object?>
                {
                    ["correlationId"] = context.TraceIdentifier
                })
                .ExecuteAsync(context);
        });
    });

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Banking.ApiGateway terminated unexpectedly during startup.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
