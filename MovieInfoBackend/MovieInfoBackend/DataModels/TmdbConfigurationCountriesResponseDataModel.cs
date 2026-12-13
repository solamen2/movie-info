using System.Collections.Frozen;

namespace MovieInfoBackend.DataModels;

public record TmdbConfigurationCountriesResponseDataModel
{
    // NOTE: Cannot be created from response directly, since the top level of the response is an unnamed array

    public required TmdbConfigurationCountryDataModel[] Countries { get; init; }

    public override string ToString()
    {
        return $"Countries:\n*****\n{string.Join("\n\n", Countries)}";
    }

    public class ConfigurationCountriesLookup(FrozenDictionary<string, string> dict)
    {
        public FrozenDictionary<string, string> Iso31661ToEnglishCountryNameDictionary { get; } = dict;
    }

    public ConfigurationCountriesLookup? GetConfigurationCountriesLookup()
    {
        if (Countries == null || Countries.Length <= 0)
        {
            return null;
        }

        Dictionary<string, string> Iso31661ToEnglishCountryNameDictionary = [];

        foreach (TmdbConfigurationCountryDataModel country in Countries)
        {
            Iso31661ToEnglishCountryNameDictionary[country.Iso31661] = country.EnglishName;
        }

        return new ConfigurationCountriesLookup(Iso31661ToEnglishCountryNameDictionary.ToFrozenDictionary());
    }
}