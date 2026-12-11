using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class AppLogTests
{
    [Theory]
    [InlineData("/src/MovieInfoBackend/Endpoints/MovieEndpoint.cs", "GetImdbId", "MovieEndpoint.GetImdbId")]
    [InlineData(@"C:\src\MovieInfoBackend\Endpoints\MovieEndpoint.cs", "Map", "MovieEndpoint.Map")]  // built on Windows
    [InlineData("MovieEndpoint.cs", "Map", "MovieEndpoint.Map")]
    [InlineData("/src/MovieInfoBackend/HttpClients/OmdbHttpClient.cs", ".ctor", "OmdbHttpClient")]  // a constructor
    [InlineData("/src/MovieInfoBackend/Program.cs", "<Main>$", "Program")]  // top-level statements
    [InlineData("/src/MovieInfoBackend/Program.cs", "", "Program")]
    public void GetCaller_NamesTheClassAndMethod(string filePath, string memberName, string expected)
    {
        Assert.Equal(expected, AppLog.GetCaller(filePath, memberName));
    }

    [Fact]
    public void Here_IsFilledInByTheCompiler()
    {
        // Only checks that the call compiles without arguments and gives a logger; what it logs as is GetCaller's job
        Assert.NotNull(AppLog.Here());
    }
}
