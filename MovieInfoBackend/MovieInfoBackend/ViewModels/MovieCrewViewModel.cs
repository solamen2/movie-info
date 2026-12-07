using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record MovieCrewViewModel
{
    public MovieCrewViewModel(TmdbMovieCrewDataModel movieCrewDataModel)
    {
        this.TmdbId = movieCrewDataModel.Id;
        this.Name = movieCrewDataModel.Name;
    }

    public int TmdbId { get; }
    public string Name { get; }

    public override string ToString()
    {
        return $"TmdbId: {TmdbId}\nName: {Name}";
    }
}
