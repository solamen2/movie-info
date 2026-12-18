using System.Text.Json.Serialization;

namespace MovieInfoBackend.DataModels;

public record TmdbTvEpisodeExternalIdsResponseDataModel
{
    [JsonPropertyName("id")]
    public int? TmdbId { get; init; }  // Missing when the answer came as part of another (see the "append_to_response" calls in TmdbHttpClient)
    [JsonPropertyName("imdb_id")]
    public required string? ImdbId { get; init; }
    [JsonPropertyName("freebase_mid")]
    public required string? FreebaseMid { get; init; }
    [JsonPropertyName("freebase_id")]
    public required string? FreebaseId { get; init; }
    [JsonPropertyName("tvdb_id")]
    public int? TvdbId { get; init; }
    [JsonPropertyName("tvrage_id")]
    public int? TvRageId { get; init; }
    [JsonPropertyName("wikidata_id")]
    public required string? WikidataId { get; init; }

    public override string ToString()
    {
        return $"TmdbId: {TmdbId}\nImdbId: {ImdbId}\nFreebaseMid: {FreebaseMid}\nFreebaseId: {FreebaseId}\nTvdbId: {TvdbId}\nTvRageId: {TvRageId}\nWikidataId: {WikidataId}";
    }

}
