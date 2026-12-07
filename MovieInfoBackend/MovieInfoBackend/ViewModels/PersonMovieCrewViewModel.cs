using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record PersonMovieCrewViewModel
{
    public PersonMovieCrewViewModel(TmdbPersonMovieCrewDataModel tmdbPersonMovieCrewDataModel,
                                    Guid? testGuid = null)
    {
        this.ID = testGuid ?? Guid.NewGuid();
        this.TmdbId = tmdbPersonMovieCrewDataModel.Id;
        this.Title = tmdbPersonMovieCrewDataModel.Title;
        this.OriginalTitle = tmdbPersonMovieCrewDataModel.OriginalTitle;
        this.PosterPath = tmdbPersonMovieCrewDataModel.PosterPath;
        this.ReleaseDate = tmdbPersonMovieCrewDataModel.ReleaseDate;
        this.Department = tmdbPersonMovieCrewDataModel.Department;
        this.Job = tmdbPersonMovieCrewDataModel.Job;
    }

    public Guid ID { get; }
    public int TmdbId { get; }
    public string Title { get; }
    public string OriginalTitle { get; }
    public string? PosterPath { get; }
    public string? ReleaseDate { get; }  // Actually a date, of course
    public string Department { get; }
    public string Job { get; }

    public override string ToString()
    {
        return $"ID: {ID}\nTmdbId: {TmdbId}\nTitle: {Title}\nOriginalTitle: {OriginalTitle}\nPosterPath: {PosterPath}\nReleaseDate: {ReleaseDate}\nDepartment: {Department}\nJob: {Job}";
    }
}
