using System.Text.Json.Nodes;

namespace TestMovieInfoBackend;

// The responses saved in the TestData folder, as the sites the app gets its data from sent them
public static class TestFiles
{
    public static string Read(string filename)
    {
        string testData = File.ReadAllText($"../../../TestData/{filename}");

        return String.IsNullOrWhiteSpace(testData) ? throw new ArgumentException($"{filename} is not valid test data.") : testData;
    }

    // A details response as the TMDB sends it when asked to append others to it: each of those under its name, without
    // the "id" it has as a response of its own
    public static string ReadWithAppended(string detailsFile, params (string Name, string File)[] parts)
    {
        JsonObject details = JsonNode.Parse(Read(detailsFile))?.AsObject() ?? throw new ArgumentException($"{detailsFile} is not a JSON object.");
        foreach ((string name, string file) in parts)
        {
            JsonObject part = JsonNode.Parse(Read(file))?.AsObject() ?? throw new ArgumentException($"{file} is not a JSON object.");
            part.Remove("id");
            details[name] = part;
        }

        return details.ToJsonString();
    }
}
