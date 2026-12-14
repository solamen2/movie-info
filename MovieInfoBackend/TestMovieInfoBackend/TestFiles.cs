namespace TestMovieInfoBackend;

// The responses saved in the TestData folder, as the sites the app gets its data from sent them
public static class TestFiles
{
    public static string Read(string filename)
    {
        string testData = File.ReadAllText($"../../../TestData/{filename}");

        return String.IsNullOrWhiteSpace(testData) ? throw new ArgumentException($"{filename} is not valid test data.") : testData;
    }
}
