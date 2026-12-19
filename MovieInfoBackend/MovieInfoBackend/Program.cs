using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieInfoBackend.Helpers;
using MovieInfoBackend.Endpoints;
using Scalar.AspNetCore;
using MovieInfoBackend.Auth;
using MovieInfoBackend.Areas.Identity.Data;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.ViewModels;
using System.Security.Claims;
using Serilog;
using Polly;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.HttpOverrides;
using System.Security.Cryptography.X509Certificates;
using System.IO.Compression;
using System.Net;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
WebApplication app;
string? missingDatabaseSetting = null;  // The name of the connection string setting, when it has no value (see ConfigDatabase)

ConfigLogging();
try
{
    AddServices();
    ConfigDatabase();
    ConfigAuth();

    // Nothing is logged before this: the logger only exists once the app is built
    app = builder.Build();

    if (missingDatabaseSetting != null)
    {
        // Not fatal: the pages, the health check and whatever else needs no database still work, which is all that
        // the check of a newly built image asks of the app (see .github/workflows/build-docker-image.yml)
        AppLog.Here().Error($"No database connection string is configured ({missingDatabaseSetting} is not set): logging in and registering will fail, and the database is not migrated.");
    }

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

    AppLog.Here().Information("Starting app...");
    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)  // which "dotnet ef" stops the app with, on purpose
{
    AppLog.Here().Fatal(ex, "Application terminated unexpectedly");

    // The logger only exists once the app is built, so a failure before then (bad configuration, say) would
    // leave no trace in the logs without this. The exit code tells the host that this was not a normal stop.
    Console.Error.WriteLine($"Application terminated unexpectedly: {ex}");
    Environment.ExitCode = 1;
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
            // NOTE: No CORS policy on purpose. The frontend is served by this app (or, in local development, by Vite, which passes
            // /api on to it), so the browser only ever calls the API from the API's own origin. Without a policy, browsers
            // refuse to let any other site's pages read it.
            // Every entry counts as 1 towards the limit (see SetSize where entries are added), so this is a number of entries.
            // At the limit nothing more is cached until entries expire, which caps the memory that requests for ever-new
            // IDs and searches can take up.
            .AddMemoryCache(options => options.SizeLimit = ProgramConfig.MaxCachedItems)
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
            // The default level ("Fastest") leaves the responses two to three times as big: the /oscars response is some
            // 950 KB with it and 370 KB with this one, and the frontend's script 130 KB and 100 KB. The extra work is
            // a few milliseconds for most responses, and some tens of milliseconds for /oscars.
            .Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal)
            .ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());  // serializes enums as string, not backing int
            })
            .AddRateLimiter(rlOptions =>
            {
                rlOptions.RejectionStatusCode = 429;
                // Four limits. The APIs that get their data from other sites (the ones with TokenRateLimiterPolicyName)
                // have two: first the one here, per logged-in user, so that no single user can use up the second, which
                // is one allowance for the whole app (see below). The identity API has its own (further below), and
                // registering has one more on top of that, here.
                rlOptions.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    // Registering is open to anyone (an account can do nothing until it is made a search user in the
                    // database), so whoever registers a lot is shut out of it for the rest of the hour
                    if (httpContext.Request.Path.Equals(ProgramConstants.RegisterRoute, StringComparison.OrdinalIgnoreCase))
                    {
                        return RateLimitPartition.GetFixedWindowLimiter(
                            partitionKey: "register-" + (httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
                            factory: _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = ProgramConfig.RegistrationsPerHourPerAddress,
                                Window = TimeSpan.FromHours(1),
                                QueueLimit = 0,
                            });
                    }

                    string? policyName = httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
                    string? userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
                    return policyName != ProgramConstants.TokenRateLimiterPolicyName || userId == null
                        ? RateLimitPartition.GetNoLimiter("")
                        : RateLimitPartition.GetTokenBucketLimiter(userId, _ => new TokenBucketRateLimiterOptions
                        {
                            // Five sixths of what the whole app gets: one busy user (or the end-to-end tests, which run as
                            // one user) fits, with a little left for everyone else
                            TokenLimit = 50,
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 5,
                            ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                            TokensPerPeriod = 5,
                            AutoReplenishment = true,
                        });
                });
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
                // For logging in, registering and the rest of the identity API: unlike the limiter above, which keeps the
                // whole app under the limits of the sites it gets its data from, this one is per caller, and is there to
                // slow down password guessing and mass registration. Callers are told apart by IP address, since most of
                // these requests come from someone who isn't logged in.
                rlOptions.AddPolicy(ProgramConstants.IdentityRateLimiterPolicyName, httpContext =>
                    RateLimitPartition.GetSlidingWindowLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = ProgramConfig.IdentityRequestsPerMinutePerAddress,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 6,  // the count slides along in 10-second steps
                            QueueLimit = 0,  // over the limit is refused right away (429), not kept waiting
                        }));
            });

    if (!builder.Environment.IsDevelopment())
    {
        // Everywhere but in local development the app runs behind a proxy (Fly.io's, Azure Container Apps') that handles
        // HTTPS and passes requests on over HTTP, naming the real caller and scheme in X-Forwarded-For and
        // X-Forwarded-Proto. Taking those over makes the app see requests as the browser sent them: as HTTPS (for the
        // login cookie's Secure flag, HSTS and the HTTPS redirect) and from the caller's address (for the identity rate
        // limiter).
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // By default the headers are only trusted from a proxy on this machine. The proxies here are on other
            // machines, at addresses that change, and they are the only way to reach the app's port.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
        builder.Services.AddHttpsRedirection(options => options.HttpsPort = 443);
        // Browsers that have been to the site once go straight to HTTPS for the next year
        builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));
    }

    // The datasets that are downloaded whole and shared by every request (see SharedDataset)
    builder.Services.AddSingleton<SharedDataset<OscarsViewModel>>();
    builder.Services.AddSingleton<SharedDataset<InflationDataModel>>();

    AddApiHttpClient<SuggestionHttpClient>();
    AddApiHttpClient<OmdbHttpClient>();
    AddApiHttpClient<TmdbHttpClient>();
    AddApiHttpClient<OscarsHttpClient>();
    AddApiHttpClient<WikipediaHttpClient>();
    AddApiHttpClient<WikidataHttpClient>(retries: 1);  // Only one retry: it shares the client's short timeout (see WikidataHttpClient)
    AddApiHttpClient<InflationHttpClient>();

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddOpenApi();
    }
}

// A client for one of the sites the app gets its data from
void AddApiHttpClient<TClient>(int retries = 3) where TClient : class
{
    builder.Services.AddHttpClient<TClient>()
                        // The default is 100 seconds, which no request should wait for a site that doesn't answer. The time
                        // is for a call as a whole, retries included. (A client that sets its own in its constructor keeps that.)
                        .ConfigureHttpClient(httpClient => httpClient.Timeout = ProgramConfig.SourceTimeout)
                        // Asks the site to compress its answers (and unpacks them), which they aren't otherwise: a TV series'
                        // credits or a Wikipedia page's text is then a quarter to a third of the size to download
                        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.WaitAndRetryAsync(retries, retryNumber => TimeSpan.FromMilliseconds(600)))  // Retry with 0.6 second delay
                        .AddTransientHttpErrorPolicy(policyBuilder =>
                            policyBuilder.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)))  // If more than 5 exceptions happen, break for 30 seconds
                        .SetHandlerLifetime(TimeSpan.FromMinutes(15));  // Dispose every 15 minutes so DNS updates can work (on that timeframe)
}

void ConfigDatabase()
{
    // Add DB
    string connectionStringName;

    if (builder.Environment.IsProduction())
    {
        connectionStringName = "MOVIE_INFO_AZURE_PROD_DB";  // from environment variable
    }
    else if (builder.Environment.IsStaging())
    {
        connectionStringName = "MOVIE_INFO_AZURE_STAGE_DB";  // from environment variable
    }
    else if (builder.Environment.IsEnvironment(ProgramConstants.DevSiteEnvironmentName))
    {
        connectionStringName = "MOVIE_INFO_AZURE_DEV_DB";  // from environment variable
    }
    else  // should be builder.Environment.IsDevelopment()
    {
        connectionStringName = ProgramConfig.DbConnType switch
        {
            // from launch.json environment variable
            LocalDbConnType.Local => "MOVIE_INFO_LOCAL_DB",
            // from .env file (but same as previous with host as "host.docker.internal" instead of "localhost")
            LocalDbConnType.LocalDocker => "MOVIE_INFO_LOCAL_DOCKER_DB",
            // from .env file using --env-file in Docker, or from launch.json envFile outside of Docker
            LocalDbConnType.AzureDev => "MOVIE_INFO_AZURE_DEV_DB",
            // should never happen currently
            _ => throw new ArgumentException("LocalDbConnType must be one of the expected values."),
        };
    }

    string? connectionString = builder.Configuration.GetConnectionString(connectionStringName);
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        // The app starts all the same (see where this is logged, once there is a logger), and says what is missing
        // whenever something does need the database
        missingDatabaseSetting = $"ConnectionStrings__{connectionStringName}";
        builder.Services.AddDbContext<MovieInfoDbContext>(_ =>
            throw new InvalidOperationException($"No database connection string is configured: {missingDatabaseSetting} is not set."));
    }
    else
    {
        builder.Services.AddDbContext<MovieInfoDbContext>(options => options.UseSqlServer(connectionString,
            // The databases are Azure SQL, where a connection can fail for a moment (above all while a serverless
            // database wakes up): such failures are tried again a few times before they count
            sqlServerOptions => sqlServerOptions.EnableRetryOnFailure()));
        // Migrates the database, in the background (see the class for why, and for what happens when it fails)
        builder.Services.AddHostedService<DatabaseMigrator>();
    }
    // Closes database connections that are no longer in use (see the class for why)
    builder.Services.AddHostedService<IdleDatabaseConnectionCloser>();
}

void ConfigAuth()
{
    // Authentication
    builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
        .AddIdentityCookies();
    builder.Services.AddIdentityCore<ApplicationUser>(options =>
        {
            // After this many failed logins in a row an account is locked for a while (5 minutes by default), and
            // ILockoutNotifier is told
            options.Lockout.MaxFailedAccessAttempts = ProgramConfig.MaxFailedLogins;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<MovieInfoDbContext>()
        .AddUserManager<LockoutNotifyingUserManager>()
        .AddApiEndpoints();
    builder.Services.Configure<LockoutEmailOptions>(builder.Configuration.GetSection(LockoutEmailOptions.SectionName));
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddSingleton<ILockoutEmailSender, SmtpLockoutEmailSender>();
    builder.Services.AddSingleton<ILockoutNotifier, EmailLockoutNotifier>();
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        // Secure: the browser only ever sends the cookie over HTTPS. Not in local development, which is plain HTTP.
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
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
    IDataProtectionBuilder dataProtectionBuilder = builder.Services.AddDataProtection()
        .SetApplicationName("movie-info")
        .PersistKeysToDbContext<MovieInfoDbContext>();
    // The keys are encrypted in the database with a certificate that only the app has (from its secrets: environment
    // variables DataProtection__CertificatePfxBase64 and DataProtection__CertificatePassword), so that the database
    // alone is not enough to forge a login cookie. Keys stored before there was a certificate stay readable.
    X509Certificate2? dataProtectionCertificate = DataProtectionCertificateHelper.LoadCertificate(
        builder.Configuration["DataProtection:CertificatePfxBase64"], builder.Configuration["DataProtection:CertificatePassword"]);
    if (dataProtectionCertificate != null)
    {
        dataProtectionBuilder.ProtectKeysWithCertificate(dataProtectionCertificate);
    }
    else if (!builder.Environment.IsDevelopment())
    {
        AppLog.Here().Warning("No data protection certificate is configured: the keys that login cookies are encrypted with are stored unencrypted in the database.");
    }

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

void SetUpApp()
{
    if (!app.Environment.IsDevelopment())
    {
        // First, so that everything after it sees the request as the browser sent it (see ForwardedHeadersOptions above)
        app.UseForwardedHeaders();
    }

    // Set up exception handling and APIs
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
        // The API reference pages. On a developer's own machine only: the sites (including the dev site, whose
        // environment is "Dev") have none.
        app.MapOpenApi();
        app.MapScalarApiReference();
    }
    else
    {
        app.UseExceptionHandler();  // answers with problem details (see AddProblemDetails), without the exception's own details

        // Only under the site's own host names, and only over HTTPS. Not for the health check: the host calls it
        // directly, by the machine's address and over HTTP, and would take a refusal or a redirect for a failure.
        // (The host names are "SiteHostNames" in the environment's appsettings file. Not the framework's own
        // "AllowedHosts" setting, which has no exceptions.)
        string[] siteHostNames = app.Configuration.GetSection("SiteHostNames").Get<string[]>() ?? [];
        app.UseHsts();
        app.UseWhen(context => !context.Request.Path.StartsWithSegments(ProgramConstants.HealthCheckRoute),
            branch => branch
                .Use(async (context, next) =>
                {
                    if (siteHostNames.Length > 0 && !SiteHostNamesHelper.IsSiteHostName(context.Request.Host.Host, siteHostNames))
                    {
                        context.Response.StatusCode = StatusCodes.Status400BadRequest;
                        return;
                    }

                    await next(context);
                })
                .UseHttpsRedirection());
    }

    UseSecurityHeaders();

    // Normally implied, and then first of all. Spelled out here so that what is above also applies to the requests that
    // the login and permission checks (which come right after routing) turn away.
    app.UseRouting();

    // Map authN routes
    RouteGroupBuilder apiGroup = app.MapGroup(ProgramConstants.ApiRoutePrefix);
    apiGroup.MapIdentityApi<ApplicationUser>()
        .RequireRateLimiting(ProgramConstants.IdentityRateLimiterPolicyName)
        // The identity API also has routes to change an account's password and email, to reset a password and to set up
        // two-factor login. The frontend uses none of them, and with them anyone who can log in to a shared account (the
        // demo account) could take it over. So only the routes in use exist; the others answer as if they weren't there.
        .AddEndpointFilter(async (context, next) =>
            ProgramConstants.IdentityRoutesInUse.Contains(context.HttpContext.Request.Path.Value ?? "", StringComparer.OrdinalIgnoreCase)
                ? await next(context)
                : Results.NotFound())
        // The identity API can also log in with a token that it returns, instead of with a cookie: that is what it
        // does unless asked for a cookie. Tokens are not set up here (the frontend only uses the cookie), so a login
        // without that was a 500. It is told what to ask for instead.
        .AddEndpointFilter(async (context, next) =>
            context.HttpContext.Request.Path.Equals(ProgramConstants.LoginRoute, StringComparison.OrdinalIgnoreCase)
            && !IsTrue(context.HttpContext.Request.Query["useCookies"]) && !IsTrue(context.HttpContext.Request.Query["useSessionCookies"])
                ? Results.Problem(detail: $"This app logs in with a cookie only: call {ProgramConstants.LoginRoute}?useCookies=true.", statusCode: StatusCodes.Status400BadRequest)
                : await next(context));

    // Anything else under /api is not there, whatever the method: a 404. Without this, an address that no API has
    // would get the frontend's page, as every address without a route of its own does (see MapFallbackToFile below):
    // a 200 with HTML, to a caller that expects JSON. (This also answers a call to an API that is there, but by another
    // method or with another kind of body than it takes.)
    app.Map($"{ProgramConstants.ApiRoutePrefix}/{{**path}}", () => Results.NotFound())
        .ExcludeFromDescription();

    // Tells the host (the health check in fly.toml) that the app is listening, without touching the database
    app.MapGet(ProgramConstants.HealthCheckRoute, () => Results.Ok());

    // Compress responses for clients that accept it (must come before the static files and endpoints it compresses)
    app.UseResponseCompression();

    // For React
    StaticFileOptions staticFileOptions = new()
    {
        // How long the browser may keep each of the frontend's files without asking for it again
        OnPrepareResponse = context =>
        {
            context.Context.Response.Headers.CacheControl =
                context.Context.Request.Path.StartsWithSegments("/assets")
                    // The built script and style sheet: their names change whenever their contents do, so for good
                    ? "public, max-age=31536000, immutable"
                    : context.File.Name == "index.html"
                        // The page that names those files: always checked, so that a new version of the app is picked up at once
                        ? "no-cache"
                        // Icons and logos
                        : "public, max-age=86400";
        },
    };
    app.UseDefaultFiles();
    app.UseStaticFiles(staticFileOptions);
    app.MapFallbackToFile("/index.html", staticFileOptions);

    // Logging: one line per request to the API, with what was asked for and by whom, since the path alone
    // ("/api/movie") doesn't say. An unhandled exception is logged with that line too, which is why the endpoints
    // don't catch and log their own.
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath}{QueryString} responded {StatusCode} in {Elapsed:0.0000} ms for {Username}";
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            // The query string is as the browser sent it, so still encoded: a line break in it can't break up the log entry
            diagnosticContext.Set("QueryString", httpContext.Request.QueryString.Value ?? "");
            diagnosticContext.Set("Username", httpContext.User.Identity?.Name ?? "<not logged in>");
        };
    });

    // Rate limiting (one policy for the identity API, another for the APIs that get their data from other sites)
    app.UseRateLimiter();
}

static bool IsTrue(Microsoft.Extensions.Primitives.StringValues queryValue)
{
    return bool.TryParse(queryValue, out bool value) && value;
}

void UseSecurityHeaders()
{
    // The frontend's page has a script written into it (see index.html there), which the content security policy has
    // to list by its hash. Taken from the page as it was built, so the two can't get out of step. There is no page
    // when the frontend is served by Vite (local development).
    string indexPath = Path.Combine(app.Environment.WebRootPath ?? "", "index.html");
    IReadOnlyList<string> inlineScriptHashes = File.Exists(indexPath)
        ? SecurityHeadersHelper.GetInlineScriptHashes(File.ReadAllText(indexPath))
        : [];
    IReadOnlyDictionary<string, string> securityHeaders = SecurityHeadersHelper.GetSecurityHeaders(SecurityHeadersHelper.GetContentSecurityPolicy(inlineScriptHashes));

    app.Use(async (context, next) =>
    {
        // The API reference pages (local development only, see MapScalarApiReference) load their scripts from another site
        bool isApiReference = context.Request.Path.StartsWithSegments("/scalar") || context.Request.Path.StartsWithSegments("/openapi");
        if (!isApiReference)
        {
            foreach ((string? name, string? value) in securityHeaders)
            {
                context.Response.Headers[name] = value;
            }
        }

        await next(context);
    });
}