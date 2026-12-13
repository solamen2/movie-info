using System.Collections.Frozen;

namespace MovieInfoBackend.DataModels;

public record TmdbConfigurationLanguagesResponseDataModel
{
    // NOTE: Cannot be created from response directly, since the top level of the response is an unnamed array

    public required TmdbConfigurationLanguageDataModel[] Languages { get; init; }

    public override string ToString()
    {
        return $"Languages:\n*****\n{string.Join("\n\n", Languages)}";
    }

    public class ConfigurationLanguagesLookup(FrozenDictionary<string, string> dict)
    {
        public FrozenDictionary<string, string> Iso6391ToEnglishLanguageNameDictionary { get; } = dict;
    }

    public ConfigurationLanguagesLookup? GetConfigurationLanguagesLookup()
    {
        if (Languages == null || Languages.Length <= 0)
        {
            return null;
        }

        Dictionary<string, string> Iso6391ToEnglishLanguageNameDictionary = [];

        foreach (TmdbConfigurationLanguageDataModel language in Languages)
        {
            Iso6391ToEnglishLanguageNameDictionary[language.Iso6391] = language.EnglishName;
        }

        return new ConfigurationLanguagesLookup(Iso6391ToEnglishLanguageNameDictionary.ToFrozenDictionary());
    }
}