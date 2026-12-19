using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using MovieInfoBackend.Areas.Identity.Data;
using MovieInfoBackend.Auth;

namespace TestMovieInfoBackend.Endpoints;

// The whole app (Program.cs: its services, middleware and endpoints), run in memory and called through HttpClients
// that never touch the network. It is set up as the production site is, with two things put in the place of what a
// test can't reach:
//   - the database is SQLite, in memory, instead of SQL Server. Its tables are made from the app's model, not by
//     the app's migrations (which are written for SQL Server), so the migrations are not what is tested here. Users
//     are real ones: registered in that database, and logged in through the app's own login route.
//   - the sites the app gets its data from are all a StubSources (see Sources), which answers with saved responses.
// Every test makes an app of its own, so each starts with an empty cache, no users, and full rate limits.
public sealed class TestApp : WebApplicationFactory<Program>
{
    // A host name the production site answers to (see SiteHostNames in appsettings.Production.json)
    public static readonly Uri SiteAddress = new("https://movieinfo.dev");

    // What the frontend's page is to these tests: something to tell from an API's answer
    public const string IndexHtml = "<!DOCTYPE html><html><head><title>Movie Info</title></head><body><div id=\"root\"></div></body></html>";

    // The test accounts' password. Made up anew for each run, so that no password is written in the code: letters
    // of both cases, a digit and a symbol (which Identity asks for), then random characters.
    private static readonly string Password = $"Aa1!{Guid.NewGuid():N}";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");  // The database lasts as long as this connection is open
    private readonly string _webRoot = Directory.CreateTempSubdirectory("movie-info-tests-").FullName;
    private int _users;

    public StubSources Sources { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        // Before the app starts, as the app reads its data protection keys from the database when it does
        using (MovieInfoDbContext db = new(new DbContextOptionsBuilder<MovieInfoDbContext>().UseSqlite(_connection).Options))
        {
            db.Database.EnsureCreated();
        }
        // The frontend is not built for these tests, so its page is this file
        File.WriteAllText(Path.Combine(_webRoot, "index.html"), IndexHtml);

        builder.UseEnvironment("Production");
        builder.UseWebRoot(_webRoot);
        // The app logs to the console, which is the test run's output: only what stops the app is worth showing there.
        // (The tests cause plenty of warnings and errors on purpose, and the app has no database connection string.)
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Serilog:MinimumLevel:Default"] = "Fatal",
            ["Serilog:MinimumLevel:Override:Microsoft"] = "Fatal",
            ["Serilog:MinimumLevel:Override:Microsoft.AspNetCore.Hosting"] = "Fatal",
            ["Serilog:MinimumLevel:Override:Microsoft.AspNetCore.Mvc"] = "Fatal",
            ["Serilog:MinimumLevel:Override:Microsoft.AspNetCore.Routing"] = "Fatal",
            ["Serilog:MinimumLevel:Override:Microsoft.EntityFrameworkCore"] = "Fatal",
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<MovieInfoDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<MovieInfoDbContext>>();
            services.AddDbContext<MovieInfoDbContext>(options => options.UseSqlite(_connection));

            // For every one of the app's HTTP clients. What the app puts around its calls (the retries and the
            // circuit breaker, see AddApiHttpClient in Program.cs) stays in place.
            services.ConfigureAll<HttpClientFactoryOptions>(options =>
                options.HttpMessageHandlerBuilderActions.Add(handlerBuilder => handlerBuilder.PrimaryHandler = Sources));
        });
    }

    // A client that calls the app as a browser on the site would, and keeps the cookies it is sent. Not logged in.
    public HttpClient CreateSiteClient()
    {
        return CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SiteAddress, AllowAutoRedirect = false });
    }

    // Registers a user (in the database, as the owner enables accounts for searching there) and returns their email address
    public async Task<string> AddUser(bool isSearchUser)
    {
        string email = $"user{Interlocked.Increment(ref _users)}@example.com";
        using IServiceScope scope = Services.CreateScope();
        UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        IdentityResult result = await userManager.CreateAsync(new ApplicationUser { UserName = email, Email = email, IsSearchUser = isSearchUser }, Password);
        Assert.True(result.Succeeded, string.Join(" ", result.Errors.Select(error => error.Description)));

        return email;
    }

    // A client that is logged in (through the app's login route, as the frontend does it) as a newly registered user
    public async Task<HttpClient> LogIn(bool isSearchUser = true)
    {
        string email = await AddUser(isSearchUser);
        HttpClient client = CreateSiteClient();
        using HttpResponseMessage response = await LogIn(client, email);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }

    public static Task<HttpResponseMessage> LogIn(HttpClient client, string email, string query = "?useCookies=true", string? password = null)
    {
        return client.PostAsJsonAsync($"/api/login{query}", new { email, password = password ?? Password });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            Sources.Dispose();
            if (Directory.Exists(_webRoot))  // The base class disposes more than once
            {
                Directory.Delete(_webRoot, recursive: true);
            }
        }
    }
}
