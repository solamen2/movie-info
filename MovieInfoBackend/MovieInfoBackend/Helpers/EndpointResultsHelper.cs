using Serilog;

namespace MovieInfoBackend.Helpers;

public static class EndpointResultsHelper
{
    // For an item that was found, but whose details can't be put together because a source they need gave no (usable)
    // answer. That is neither the caller's mistake (400 / 404) nor a bug in this app (500), so it is a 502, with a
    // message the frontend shows as it is. `what` names the item ("movie"), `request` identifies it in the log.
    public static IResult SourceDataUnavailable(string what, string sources, string request)
    {
        Log.Warning($"The /{what.Replace(" ", "").ToLowerInvariant()} request '{request}' failed: {sources} did not return everything needed.");

        return Results.Problem(
            detail: $"The {what} was found, but some of its details could not be loaded from {sources}.",
            statusCode: StatusCodes.Status502BadGateway);
    }
}
