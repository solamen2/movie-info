using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record TvSeasonEpisodeCrewViewModel
{
    public TvSeasonEpisodeCrewViewModel(TmdbTvSeasonEpisodeCrewDataModel tmdbTvSeasonEpisodeCrewDataModel)
    {
        this.Name = tmdbTvSeasonEpisodeCrewDataModel.Name;
    }

    public string Name { get; }

    public override string ToString()
    {
        return $"Name: {Name}";
    }
}
