using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record PersonMovieCastViewModel
{
    public PersonMovieCastViewModel(TmdbPersonMovieCastDataModel tmdbPersonMovieCastDataModel,
                                    Guid? testGuid = null)
    {
        this.ID = testGuid ?? Guid.NewGuid();
        this.TmdbId = tmdbPersonMovieCastDataModel.Id;
        this.Title = tmdbPersonMovieCastDataModel.Title;
        this.OriginalTitle = tmdbPersonMovieCastDataModel.OriginalTitle;
        this.PosterPath = tmdbPersonMovieCastDataModel.PosterPath;
        this.ReleaseDate = tmdbPersonMovieCastDataModel.ReleaseDate;
        this.Character = tmdbPersonMovieCastDataModel.Character;
    }

    public Guid ID { get; }
    public int TmdbId { get; }
    public string Title { get; }
    public string OriginalTitle { get; }
    public string? PosterPath { get; }
    public string? ReleaseDate { get; }  // Actually a date, of course
    public string Character { get; }

    public override string ToString()
    {
        return $"ID: {ID}\nTmdbId: {TmdbId}\nTitle: {Title}\nOriginalTitle: {OriginalTitle}\nPosterPath: {PosterPath}\nReleaseDate: {ReleaseDate}\nCharacter: {Character}";
    }
}
