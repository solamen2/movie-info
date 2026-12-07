using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record PersonViewModel
{
    public PersonViewModel(SuggestionViewModel suggestionViewModel, 
                           TmdbPersonResponseDataModel tmdbPersonDataModel, 
                           TmdbPersonMovieCreditsResponseDataModel tmdbPersonMovieCreditsDataModel,
                           TmdbPersonTvSeriesCreditsResponseDataModel tmdbPersonTvSeriesCreditsDataModel,
                           TmdbPersonImagesResponseDataModel tmdbPersonImagesDataModel,
                           string? wikipediaLink,
                           List<OscarAwardViewModel>? oscars,
                           Guid? testGuid = null)
    {
        this.Image = suggestionViewModel.Image;
        this.ImdbId = suggestionViewModel.ItemID;
        this.Name = suggestionViewModel.Name;
        this.ImdbRank = suggestionViewModel.Rank;
        this.KnownForMovies = suggestionViewModel.KnownFor;
        this.AlsoKnownAs = tmdbPersonDataModel.AlsoKnownAs.ToList();
        this.Biography = tmdbPersonDataModel.Biography;
        this.Birthday = tmdbPersonDataModel.Birthday;
        this.Deathday = tmdbPersonDataModel.Deathday;
        this.Gender = (TmdbGenderType)tmdbPersonDataModel.Gender;
        this.Homepage = tmdbPersonDataModel.Homepage;
        this.WikipediaLink = wikipediaLink;
        this.Oscars = oscars;
        this.KnownForDepartment = tmdbPersonDataModel.KnownForDepartment;
        this.PlaceOfBirth = tmdbPersonDataModel.PlaceOfBirth;
        this.MovieCastCredits = tmdbPersonMovieCreditsDataModel.Cast
                                    .Select(tpmcdm => new PersonMovieCastViewModel(tpmcdm, testGuid))
                                    .ToList();
        this.MovieCrewCredits = tmdbPersonMovieCreditsDataModel.Crew
                                    .Select(tpmcdm => new PersonMovieCrewViewModel(tpmcdm, testGuid))
                                    .ToList();
        this.TvSeriesCastCredits = tmdbPersonTvSeriesCreditsDataModel.Cast
                                        .Select(tptscdm => new PersonTvSeriesCastViewModel(tptscdm, testGuid))
                                        .ToList();
        this.TvSeriesCrewCredits = tmdbPersonTvSeriesCreditsDataModel.Crew
                                        .Select(tptscdm => new PersonTvSeriesCrewViewModel(tptscdm, testGuid))
                                        .ToList();
        this.ProfileImages = tmdbPersonImagesDataModel.Profiles
                                .Select(tpdm => new PersonProfileImageViewModel(tpdm, testGuid))
                                .ToList();
    }

    public SuggestionImageViewModel? Image { get; }
    public string ImdbId { get; }
    public string Name { get; }
    public int? ImdbRank { get; }
    public string? KnownForMovies { get; }
    public List<string> AlsoKnownAs { get; }
    public string? Biography { get; }
    public string? Birthday { get; }  // Actually a date, of course
    public string? Deathday { get; }  // Actually a date, of course
    public TmdbGenderType Gender { get; }
    public string? Homepage { get; }
    public string? WikipediaLink { get; }  // "" when Wikipedia has no page for the person, null when the lookup failed
    public List<OscarAwardViewModel>? Oscars { get; }  // The person's Academy Award wins and nominations: empty when they have none, null only when the Oscars data could not be loaded
    public string? KnownForDepartment { get; }
    public string? PlaceOfBirth { get; }
    public List<PersonMovieCastViewModel> MovieCastCredits { get; }
    public List<PersonMovieCrewViewModel> MovieCrewCredits { get; }
    public List<PersonTvSeriesCastViewModel> TvSeriesCastCredits { get; }
    public List<PersonTvSeriesCrewViewModel> TvSeriesCrewCredits { get; }
    public List<PersonProfileImageViewModel> ProfileImages { get; }

    public override string ToString()
    {
        return $"Image:\n*****\n{Image}\n*****\nImdbId: {ImdbId}\nName: {Name}\nImdbRank: {ImdbRank}\nKnownForMovies: {KnownForMovies}\nAlsoKnownAs: {string.Join(", ", AlsoKnownAs)}\nBiography: {Biography}\nBirthday: {Birthday}\nDeathday: {Deathday}\nGender: {Gender}\nHomepage: {Homepage}\nWikipediaLink: {WikipediaLink}\nOscars:\n*****\n{(Oscars == null ? "" : string.Join("\n\n", Oscars))}\n*****\nKnownForDepartment: {KnownForDepartment}\nPlaceOfBirth: {PlaceOfBirth}\nMovieCastCredits:\n*****\n{string.Join("\n\n", MovieCastCredits)}\n*****\nMovieCrewCredits:\n*****\n{string.Join("\n\n", MovieCrewCredits)}\n*****\nTvSeriesCastCredits:\n*****\n{string.Join("\n\n", TvSeriesCastCredits)}\n*****\nTvSeriesCrewCredits:\n*****\n{string.Join("\n\n", TvSeriesCrewCredits)}\n*****\nProfileImages:\n*****\n{string.Join("\n\n", ProfileImages)}";
    }
}
