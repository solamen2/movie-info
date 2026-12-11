using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieInfoBackend.Helpers;
using MovieInfoBackend.Endpoints;
using Scalar.AspNetCore;
using MovieInfoBackend.Auth;
using MovieInfoBackend.Areas.Identity.Data;
using System.Security.Claims;
using Serilog;
using Polly;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.ResponseCompression;

var builder = WebApplication.CreateBuilder(args);
WebApplication app;

ConfigLogging();
try
{
    AppLog.Here().Information("Starting app service configuration...");
    AddServices();
    ConfigDatabase();
    ConfigAuth();

    AppLog.Here().Information("Building app...");
    app = builder.Build();

    AppLog.Here().Information("Setting up app...");
    SetUpApp();

    AppLog.Here().Information("Mapping endpoints...");
    AspectRatiosEndpoint.Map(app);
    AuthEndpoint.Map(app);
    InflationEndpoint.Map(app);
    MovieEndpoint.Map(app);
    OscarsEndpoint.Map(app);
    PersonEndpoint.Map(app);
    SuggestionEndpoint.Map(app);
    TvEpisodeEndpoint.Map(app);
    TvSeasonEndpoint.Map(app);
    TvSeriesEndpoint.Map(app);

    // Migrates once the app is listening, not before: connecting to the database takes a few seconds, which
    // every cold start would otherwise spend unable to serve even the static pages.
    app.Lifetime.ApplicationStarted.Register(() => _ = Task.Run(MigrateDatabase));

    AppLog.Here().Information("Starting app...");
    app.Run();
}
catch (Exception ex)
{
    AppLog.Here().Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

void AddServices()
{
    // Add non-auth services to the container.
    // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
    builder
        .Services
            .AddCors(options =>
            {
                options.AddDefaultPolicy(
                    policy =>
                    {
                    policy.WithOrigins("http://localhost:8080",
                                       "http://localhost:8081",
                                       "https://movie-info-flyio.fly.dev",
                                       "https://movie-info-stage.*",
                                       "https://movie-info-prod.*",
                                       "https://movieinfo.dev");
                    });
            })
            .AddMemoryCache()
            // Errors without a body of their own (unhandled exceptions, requests the framework rejects) are answered as problem details JSON,
            // which the frontend can show the message of (see getErrorResponseMessage() there)
            .AddProblemDetails()
            // The /oscars response is a few megabytes of very repetitive JSON, which compresses about tenfold
            .AddResponseCompression(options =>
            {
                options.EnableForHttps = true;  // Fly.io terminates TLS, so the app only ever sees HTTP there; this is for local HTTPS
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
            })
            .ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());  // serializes enums as string, not backing int
            })
            .AddRateLimiter(rlOptions => {
                rlOptions.RejectionStatusCode = 429;
                rlOptions.AddTokenBucketLimiter(policyName: ProgramConstants.TokenRateLimiterPolicyName, tbOptions =>
                {
                    // Rate limiter is 1 token / second, but with some buffer
                    tbOptions.TokenLimit = 60;
                    tbOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                    tbOptions.QueueLimit = 5;  // Up to 5 requests can be pending when tokens are depleted
                    tbOptions.ReplenishmentPeriod = TimeSpan.FromSeconds(10);
                    tbOptions.TokensPerPeriod = 6;
                    tbOptions.AutoReplenishment = true;
                });
            });

    builder.Services.AddHttpClient<SuggestionHttpClient>()
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.WaitAndRetryAsync(3, retryNumber => TimeSpan.FromMilliseconds(600)))  // Retry 3 times with 0.6 second delay
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)))  // If more than 5 exceptions happen, break for 30 seconds
                        .SetHandlerLifetime(TimeSpan.FromMinutes(15));  // Dispose every 15 minutes so DNS updates can work (on that timeframe)
    builder.Services.AddHttpClient<OmdbHttpClient>()
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.WaitAndRetryAsync(3, retryNumber => TimeSpan.FromMilliseconds(600)))
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)))
                        .SetHandlerLifetime(TimeSpan.FromMinutes(15));
    builder.Services.AddHttpClient<TmdbHttpClient>()
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.WaitAndRetryAsync(3, retryNumber => TimeSpan.FromMilliseconds(600)))
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)))
                        .SetHandlerLifetime(TimeSpan.FromMinutes(15));
    builder.Services.AddHttpClient<OscarsHttpClient>()
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.WaitAndRetryAsync(3, retryNumber => TimeSpan.FromMilliseconds(600)))
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)))
                        .SetHandlerLifetime(TimeSpan.FromMinutes(15));
    builder.Services.AddHttpClient<WikipediaHttpClient>()
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.WaitAndRetryAsync(3, retryNumber => TimeSpan.FromMilliseconds(600)))
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)))
                        .SetHandlerLifetime(TimeSpan.FromMinutes(15));
    builder.Services.AddHttpClient<WikidataHttpClient>()
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.WaitAndRetryAsync(1, retryNumber => TimeSpan.FromMilliseconds(600)))  // Only one retry: it shares the client's short timeout (see WikidataHttpClient)
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)))
                        .SetHandlerLifetime(TimeSpan.FromMinutes(15));
    builder.Services.AddHttpClient<InflationHttpClient>()
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.WaitAndRetryAsync(3, retryNumber => TimeSpan.FromMilliseconds(600)))
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)))
                        .SetHandlerLifetime(TimeSpan.FromMinutes(15));

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddOpenApi();
    }
}

void ConfigDatabase()
{
    // Add DB
    string? connectionString;

    if (builder.Environment.IsProduction())
    {
        connectionString = builder.Configuration.GetConnectionString("MOVIE_INFO_AZURE_PROD_DB");  // from environment variable
    }
    else if (builder.Environment.IsStaging())
    {
        connectionString = builder.Configuration.GetConnectionString("MOVIE_INFO_AZURE_STAGE_DB");  // from environment variable
    }
    else  // should be builder.Environment.IsDevelopment()
    {
        switch (ProgramConfig.DbConnType)
        {
            case LocalDbConnType.Local:
                connectionString = builder.Configuration.GetConnectionString("MOVIE_INFO_LOCAL_DB");  // from launch.json environment variable
                break;
            case LocalDbConnType.LocalDocker:
                // from .env file (but same as previous with host as "host.docker.internal" instead of "localhost")
                connectionString = builder.Configuration.GetConnectionString("MOVIE_INFO_LOCAL_DOCKER_DB");
                break;
            case LocalDbConnType.AzureDev:
                // from .env file using --env-file in Docker, or from launch.json envFile outside of Docker
                connectionString = builder.Configuration.GetConnectionString("MOVIE_INFO_AZURE_DEV_DB");
                break;
            default:  // should never happen currently
                throw new ArgumentException("LocalDbConnType must be one of the expected values.");
        }
    }

    builder.Services.AddDbContext<MovieInfoDbContext>(options => options.UseSqlServer(connectionString));
}

void ConfigAuth()
{
    // Authentication
    builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
        .AddIdentityCookies();
    builder.Services.AddIdentityCore<ApplicationUser>()
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<MovieInfoDbContext>()
        .AddApiEndpoints();
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = ProgramConfig.LoginCookieTimeout;
        options.Cookie.SameSite = SameSiteMode.Strict;
        // By default a request that isn't logged in, or isn't allowed, is redirected to a login or "access denied" page. This app has no such
        // pages on the backend, and the frontend calls the API with fetch, which would follow the redirect and get a page instead of the
        // error. Answer with the status instead, which the frontend has a message for (see describeFailedResponse there).
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
    // Needed to run multiple servers
    builder.Services.AddDataProtection()
        .SetApplicationName("movie-info")
        .PersistKeysToDbContext<MovieInfoDbContext>();

    // Authorization
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy(ProgramConstants.LoggedInUsersOnlyPolicyName, policy => 
            policy.RequireClaim(ClaimTypes.Role, ProgramConstants.LoggedInUsersOnlyPolicyClaimName));
        options.AddPolicy(ProgramConstants.SearchUsersOnlyPolicyName, policy => 
            policy.RequireClaim(ClaimTypes.Role, ProgramConstants.SearchUsersOnlyPolicyClaimName));
    });
    builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>,
        AdditionalUserClaimsPrincipalFactory>();
}

void ConfigLogging()
{
    builder.Host.UseSerilog((context, loggerConfig) =>
        loggerConfig.ReadFrom.Configuration(context.Configuration)  // NOTE: from appsettings.json
    );
}

void MigrateDatabase()
{
    // Runs in the background (see the call), so a failure is logged here: nothing else would report it
    try
    {
        AppLog.Here().Information("Migrating database...");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MovieInfoDbContext>();
        db.Database.Migrate();
    }
    catch (Exception ex)
    {
        AppLog.Here().Error(ex, "Database migration failed");
    }
}

void SetUpApp()
{
    // Set up exception handling and APIs
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
        if (ProgramConfig.DbConnType != LocalDbConnType.AzureDev)
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }
    }
    else
    {
        app.UseExceptionHandler();  // answers with problem details (see AddProblemDetails), without the exception's own details
    }

    // Map authN routes
    RouteGroupBuilder apiGroup = app.MapGroup(ProgramConstants.ApiRoutePrefix);
    apiGroup.MapIdentityApi<ApplicationUser>();

    // Tells the host (the health check in fly.toml) that the app is listening, without touching the database
    app.MapGet(ProgramConstants.HealthCheckRoute, () => Results.Ok());

    // Compress responses for clients that accept it (must come before the static files and endpoints it compresses)
    app.UseResponseCompression();

    // For React
    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.MapFallbackToFile("/index.html");

    // Logging
    app.UseSerilogRequestLogging();

    // CORS
    app.UseCors();

    // Rate limiting (used by non-auth APIs)
    app.UseRateLimiter();
}