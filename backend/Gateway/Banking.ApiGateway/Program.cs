using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();
try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((context, logger) => logger.ReadFrom.Configuration(context.Configuration).WriteTo.Console().Enrich.FromLogContext());
    builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
    builder.Services.AddHealthChecks();
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AngularDevelopment", policy =>
            policy.WithOrigins("http://localhost:4200")
                .AllowAnyHeader()
                .AllowAnyMethod());
    });

    var app = builder.Build();
    app.UseSerilogRequestLogging();
    app.UseCors("AngularDevelopment");
    app.MapHealthChecks("/health");
    app.MapGet("/gateway/info", () => new { Service = "Banking.ApiGateway", Status = "Available" }).AllowAnonymous();
    app.MapReverseProxy();
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
