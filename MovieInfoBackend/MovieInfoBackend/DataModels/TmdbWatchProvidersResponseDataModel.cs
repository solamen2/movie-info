using System.Text.Json.Serialization;

namespace MovieInfoBackend.DataModels;

public record TmdbWatchProvidersResponseDataModel
{
    [JsonPropertyName("id")]
    public int? Id { get; init; }  // Missing when the answer came as part of another (see the "append_to_response" calls in TmdbHttpClient)
    [JsonPropertyName("results")]
    public required TmdbWatchProvidersResultsDataModel Results { get; init; }

    public override string ToString()
    {
        return $"Id: {Id}\nResults:\n*****\n{Results}";
    }

}
