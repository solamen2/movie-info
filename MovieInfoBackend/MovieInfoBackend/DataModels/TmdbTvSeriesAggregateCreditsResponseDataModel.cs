using System.Text.Json.Serialization;

namespace MovieInfoBackend.DataModels;

public record TmdbTvSeriesAggregateCreditsResponseDataModel
{
    [JsonPropertyName("cast")]
    public required TmdbTvSeriesAggregateCastDataModel[] Cast { get; init; }
    [JsonPropertyName("crew")]
    public required TmdbTvSeriesAggregateCrewDataModel[] Crew { get; init; }
    [JsonPropertyName("id")]
    public int? Id { get; init; }  // Missing when the answer came as part of another (see the "append_to_response" calls in TmdbHttpClient)

    public override string ToString()
    {
        return $"Cast:\n*****\n{string.Join("\n\n", Cast)}\n*****\nCrew:\n*****\n{string.Join("\n\n", Crew)}\n*****\nId: {Id}";
    }
}