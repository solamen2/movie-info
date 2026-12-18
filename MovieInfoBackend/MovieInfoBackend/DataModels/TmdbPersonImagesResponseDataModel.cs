using System.Text.Json.Serialization;

namespace MovieInfoBackend.DataModels;

public record TmdbPersonImagesResponseDataModel
{
    [JsonPropertyName("id")]
    public int? Id { get; init; }  // Missing when the answer came as part of another (see the "append_to_response" calls in TmdbHttpClient)
    [JsonPropertyName("profiles")]
    public required TmdbProfileDataModel[] Profiles { get; init; }

    public override string ToString()
    {
        return $"Id: {Id}\nProfiles:\n*****\n{string.Join("\n\n", Profiles)}";
    }
}