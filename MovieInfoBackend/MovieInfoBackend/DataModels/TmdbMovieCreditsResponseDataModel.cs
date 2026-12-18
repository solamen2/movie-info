using System.Text.Json.Serialization;

namespace MovieInfoBackend.DataModels;

public record TmdbMovieCreditsResponseDataModel
{
    [JsonPropertyName("id")]
    public int? Id { get; init; }  // Missing when the answer came as part of another (see the "append_to_response" calls in TmdbHttpClient)
    [JsonPropertyName("cast")]
    public required TmdbMovieCastDataModel[] Cast { get; init; }
    [JsonPropertyName("crew")]
    public required TmdbMovieCrewDataModel[] Crew { get; init; }


    public override string ToString()
    {
        return $"Id: {Id}\nCast:\n*****\n{string.Join("\n\n", Cast)}\n*****\nCrew:\n*****\n{string.Join("\n\n", Crew)}";
    }
}