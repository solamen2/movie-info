using System.Collections.Frozen;
using System.Globalization;
using MovieInfoBackend.DataModels;
using static MovieInfoBackend.DataModels.TmdbConfigurationCountriesResponseDataModel;
using static MovieInfoBackend.DataModels.TmdbConfigurationLanguagesResponseDataModel;

namespace MovieInfoBackend.ViewModels;

public record TvSeriesViewModel
{
    // NOTE: If searching for an episode title in a TV show gets implemented later as a feature, don't forget to download all episodes in that case only
    public TvSeriesViewModel(SuggestionViewModel suggestionViewModel, 
                             OmdbResponseDataModel omdbDataModel,
                             TmdbTvSeriesResponseDataModel tmdbTvSeriesDataModel, 
                             TmdbTvSeriesAggregateCreditsResponseDataModel tmdbTvSeriesAggregateCreditsDataModel,
                             TmdbWatchProvidersResponseDataModel tmdbWatchProvidersDataModel,
                             ConfigurationCountriesDictionary tmdbConfigurationCountriesDictionary,
                             ConfigurationLanguagesDictionary tmdbConfigurationLanguagesDictionary,
                             string? wikipediaLink,
                             List<AspectRatioViewModel>? aspectRatios,
                             Guid? testGuid = null)
    {
        this.Image = suggestionViewModel.Image;
        this.ImdbId = suggestionViewModel.ItemID;
        this.Name = suggestionViewModel.Name;
        this.ImdbRank = suggestionViewModel.Rank;
        this.KnownForActors = suggestionViewModel.KnownFor;
        this.Years = suggestionViewModel.Years;
        this.Rated = omdbDataModel.Rated;
        if (String.IsNullOrWhiteSpace(omdbDataModel.Runtime) || omdbDataModel.Runtime == "N/A")
        {
            this.OmdbAverageEpisodeRuntimeNumber = 0;
        }
        else
        {
            this.OmdbAverageEpisodeRuntimeNumber = int.Parse(new string(omdbDataModel.Runtime.Where(char.IsDigit).ToArray()));
        }
        this.OmdbGenres = omdbDataModel.Genre;
        this.OmdbOverview = omdbDataModel.Plot;
        this.ImdbRating = omdbDataModel.ImdbRating;
        this.ImdbVotes = omdbDataModel.ImdbVotes;
        this.Creators = tmdbTvSeriesDataModel.CreatedBy
                            .Select(tcdm => new TmdbCreatorViewModel(tcdm))
                            .ToList();
        this.TmdbEpisodeRunTimes = tmdbTvSeriesDataModel.EpisodeRunTime.ToList();
        string? firstAirDateString = tmdbTvSeriesDataModel.FirstAirDate;
        if (String.IsNullOrWhiteSpace(firstAirDateString) || firstAirDateString == "N/A")
        {
            this.FirstAirDate = null;
        }
        else
        {
            this.FirstAirDate = DateOnly.ParseExact(firstAirDateString, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        this.TmdbGenres = String.Join(", ", tmdbTvSeriesDataModel.Genres.Select(tgdm => tgdm.Name));
        
        this.Homepage = tmdbTvSeriesDataModel.Homepage;
        this.WikipediaLink = wikipediaLink;
        this.AspectRatios = aspectRatios;
        this.TmdbId = tmdbTvSeriesDataModel.Id;
        FrozenDictionary<string, string>? iso6391ToEnglishLanguageNameDictionary = tmdbConfigurationLanguagesDictionary.iso6391ToEnglishLanguageNameDictionary;
        string? lastAirDateString = tmdbTvSeriesDataModel.LastAirDate;
        if (String.IsNullOrWhiteSpace(lastAirDateString) || lastAirDateString == "N/A")
        {
            this.LastAirDate = null;
        }
        else
        {
            this.LastAirDate = DateOnly.ParseExact(lastAirDateString, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        string? nextAirDateString = tmdbTvSeriesDataModel.NextEpisodeToAir?.AirDate;
        if (String.IsNullOrWhiteSpace(nextAirDateString) || nextAirDateString == "N/A")
        {
            this.NextAirDate = null;
        }
        else
        {
            this.NextAirDate = DateOnly.ParseExact(nextAirDateString, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        this.Networks = tmdbTvSeriesDataModel.Networks
                            .Select(tndm => new NetworkViewModel(tndm, testGuid))
                            .ToList();
        this.NumberOfEpisodes = tmdbTvSeriesDataModel.NumberOfEpisodes;
        this.NumberOfSeasons = tmdbTvSeriesDataModel.NumberOfSeasons;
        this.OriginCountries = "";
        FrozenDictionary<string, string>? iso31661ToEnglishCountryNameDictionary = tmdbConfigurationCountriesDictionary.iso31661ToEnglishCountryNameDictionary;
        if (iso31661ToEnglishCountryNameDictionary != null)
        {            
            this.OriginCountries = String.Join(", ", tmdbTvSeriesDataModel.OriginCountry.Select(oc => iso31661ToEnglishCountryNameDictionary[oc]));
        }
        this.OriginLanguage = "";
        if (iso6391ToEnglishLanguageNameDictionary != null)
        {            
            string iso6391LanguageCode = tmdbTvSeriesDataModel.OriginalLanguage;
            this.OriginLanguage = iso6391ToEnglishLanguageNameDictionary[iso6391LanguageCode];
        }
        this.OriginalName = tmdbTvSeriesDataModel.OriginalName;
        this.TmdbOverview = tmdbTvSeriesDataModel.Overview;
        this.ProductionCountries = String.Join(", ", tmdbTvSeriesDataModel.ProductionCountries.Select(tpcdm => tpcdm.Name));
        this.Seasons = tmdbTvSeriesDataModel.Seasons
                            .Select(ttsdm => new TvSeriesSeasonViewModel(ttsdm, testGuid))
                            .ToList();
        this.SpokenLanguages = String.Join(", ", tmdbTvSeriesDataModel.SpokenLanguages.Select(tsldm => tsldm.EnglishName));
        this.Status = tmdbTvSeriesDataModel.Status;
        this.Tagline = tmdbTvSeriesDataModel.Tagline;
        this.TvSeriesType = tmdbTvSeriesDataModel.Type;
        this.Cast = tmdbTvSeriesAggregateCreditsDataModel.Cast
                        .Select(ttsacdm => new TvSeriesCastViewModel(ttsacdm, testGuid))
                        .ToList();
        TmdbWatchProviderCountryDataModel? tmdbWatchProviderCountryDataModel = tmdbWatchProvidersDataModel?.Results?.US;
        if (tmdbWatchProviderCountryDataModel?.Buy != null)
        {
            this.WatchProvidersBuy = tmdbWatchProviderCountryDataModel.Buy
                                        .Select(twpdm => new WatchProviderViewModel(twpdm, testGuid))
                                        .ToList();
        }
        else
        {
            this.WatchProvidersBuy = new List<WatchProviderViewModel>();
        }
        if (tmdbWatchProviderCountryDataModel?.Flatrate != null)
        {
            this.WatchProvidersFlatrate = tmdbWatchProviderCountryDataModel.Flatrate
                                        .Select(twpdm => new WatchProviderViewModel(twpdm, testGuid))
                                        .ToList();
        }
        else
        {
            this.WatchProvidersFlatrate = new List<WatchProviderViewModel>();
        }
        if (tmdbWatchProviderCountryDataModel?.Rent != null)
        {
            this.WatchProvidersRent = tmdbWatchProviderCountryDataModel.Rent
                                        .Select(twpdm => new WatchProviderViewModel(twpdm, testGuid))
                                        .ToList();
        }
        else
        {
            this.WatchProvidersRent = new List<WatchProviderViewModel>();
        }
    }

    public SuggestionImageViewModel? Image { get; }
    public string ImdbId { get; }
    public string Name { get; }
    public int? ImdbRank { get; }
    public string? KnownForActors { get; }
    public string? Years { get; }
    public string Rated { get; }
    public int OmdbAverageEpisodeRuntimeNumber { get; }
    public string OmdbGenres { get; }
    public string OmdbOverview { get; }
    public string ImdbRating { get; }
    public string ImdbVotes { get; }
    public List<TmdbCreatorViewModel> Creators { get; }
    public List<int> TmdbEpisodeRunTimes { get; }
    public DateOnly? FirstAirDate { get; }
    public string TmdbGenres { get; }
    public string? Homepage { get; }
    public string? WikipediaLink { get; }  // "" when Wikipedia has no page for the TV series, null when the lookup failed
    public List<AspectRatioViewModel>? AspectRatios { get; }  // From Wikidata: empty when it lists none for the TV series, null when the lookup failed
    public int TmdbId { get; }
    public DateOnly? LastAirDate { get; }
    public DateOnly? NextAirDate { get; }
    public List<NetworkViewModel> Networks { get; }
    public int? NumberOfEpisodes { get; }
    public int NumberOfSeasons { get; }
    public string OriginCountries { get; }
    public string OriginLanguage { get; }
    public string OriginalName { get; }
    public string TmdbOverview { get; }
    public string ProductionCountries { get; }
    public List<TvSeriesSeasonViewModel> Seasons { get; }
    public string SpokenLanguages { get; }
    public string Status { get; }
    public string Tagline { get; }
    public string TvSeriesType { get; }
    public List<TvSeriesCastViewModel> Cast { get; }
    public List<WatchProviderViewModel> WatchProvidersBuy { get; }
    public List<WatchProviderViewModel> WatchProvidersFlatrate { get; }
    public List<WatchProviderViewModel> WatchProvidersRent { get; }

    public override string ToString()
    {
        return $"Image:\n*****\n{Image}\n*****\nImdbId: {ImdbId}\nName: {Name}\nImdbRank: {ImdbRank}\nKnownForActors: {KnownForActors}\nYears: {Years}\nRated: {Rated}\nOmdbAverageEpisodeRuntimeNumber: {OmdbAverageEpisodeRuntimeNumber}\nOmdbGenres: {OmdbGenres}\nOmdbOverview: {OmdbOverview}\nImdbRating: {ImdbRating}\nImdbVotes: {ImdbVotes}\nCreators:\n*****\n{string.Join("\n\n", Creators)}\n*****\nTmdbEpisodeRunTimes: {string.Join(", ", TmdbEpisodeRunTimes)}\nFirstAirDate: {FirstAirDate:MM/dd/yyy}\nTmdbGenres: {TmdbGenres}\nHomepage: {Homepage}\nWikipediaLink: {WikipediaLink}\nAspectRatios:\n*****\n{(AspectRatios == null ? "" : string.Join("\n\n", AspectRatios))}\n*****\nTmdbId: {TmdbId}\nLastAirDate: {LastAirDate:MM/dd/yyy}\nNextAirDate: {NextAirDate:MM/dd/yyy}\nNetworks:\n*****\n{string.Join("\n\n", Networks)}\n*****\nNumberOfEpisodes: {NumberOfEpisodes}\nNumberOfSeasons: {NumberOfSeasons}\nOriginCountries: {OriginCountries}\nOriginLanguage: {OriginLanguage}\nOriginalName: {OriginalName}\nTmdbOverview: {TmdbOverview}\nProductionCountries: {ProductionCountries}\nSeasons:\n*****\n{string.Join("\n\n", Seasons)}\n*****\nSpokenLanguages: {SpokenLanguages}\nStatus: {Status}\nTagline: {Tagline}\nTvSeriesType: {TvSeriesType}\nCast:\n*****\n{string.Join("\n\n", Cast)}\n*****\n*****\n*****\n*****\nWatchProvidersBuy:\n*****\n{string.Join("\n\n", WatchProvidersBuy)}\n*****\nWatchProvidersFlatrate:\n*****\n{string.Join("\n\n", WatchProvidersFlatrate)}\n*****\nWatchProvidersRent:\n*****\n{string.Join("\n\n", WatchProvidersRent)}";
    }
}
