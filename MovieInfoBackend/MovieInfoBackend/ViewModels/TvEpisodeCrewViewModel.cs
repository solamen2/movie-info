using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record TvEpisodeCrewViewModel
{
    public TvEpisodeCrewViewModel(TmdbTvEpisodeCreditsCrewDataModel tmdbTvEpisodeCreditsCrewDataModel)
    {
        this.TmdbId = tmdbTvEpisodeCreditsCrewDataModel.Id;
        this.Name = tmdbTvEpisodeCreditsCrewDataModel.Name;
    }

    public int TmdbId { get; }
    public string Name { get; }

    public override string ToString()
    {
        return $"TmdbId: {TmdbId}\nName: {Name}";
    }
}
