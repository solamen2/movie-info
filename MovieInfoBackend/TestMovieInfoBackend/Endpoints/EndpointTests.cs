
namespace TestMovieInfoBackend.Endpoints;

public class EndpointTests
{
    [Fact]
    public void Endpoint_EndpointAttributes_Exist()
    {
        // Arrange & Act & Assert

        // Verify authorization policy names exist
        Assert.NotNull(MovieInfoBackend.Helpers.ProgramConstants.LoggedInUsersOnlyPolicyName);
        Assert.NotNull(MovieInfoBackend.Helpers.ProgramConstants.SearchUsersOnlyPolicyName);
    }
}

