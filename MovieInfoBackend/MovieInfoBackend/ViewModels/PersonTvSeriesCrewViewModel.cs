using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record PersonTvSeriesCrewViewModel
{
    public PersonTvSeriesCrewViewModel(TmdbPersonTvSeriesCrewDataModel tmdbPersonTvSeriesCrewDataModel,
                                       Guid? testGuid = null)
    {
        this.ID = testGuid ?? Guid.NewGuid();
        this.TmdbId = tmdbPersonTvSeriesCrewDataModel.Id;
        this.OriginalName = tmdbPersonTvSeriesCrewDataModel.OriginalName;
        this.PosterPath = tmdbPersonTvSeriesCrewDataModel.PosterPath;
        this.FirstAirDate = tmdbPersonTvSeriesCrewDataModel.FirstAirDate;
        this.Name = tmdbPersonTvSeriesCrewDataModel.Name;
        this.Department = tmdbPersonTvSeriesCrewDataModel.Department;
        this.EpisodeCount = tmdbPersonTvSeriesCrewDataModel.EpisodeCount;
        this.FirstCreditAirDate = tmdbPersonTvSeriesCrewDataModel.FirstCreditAirDate;
        this.Job = tmdbPersonTvSeriesCrewDataModel.Job;
    }

    public Guid ID { get; }
    public int TmdbId { get; }
    public string OriginalName { get; }
    public string? PosterPath { get; }
    public string? FirstAirDate { get; }  // Actually a date, of course
    public string Name { get; }
    public string Department { get; }
    public int? EpisodeCount { get; }
    public string? FirstCreditAirDate { get; }  // Actually a date, of course
    public string Job { get; }

    public override string ToString()
    {
        return $"ID: {ID}\nTmdbId: {TmdbId}\nOriginalName: {OriginalName}\nPosterPath: {PosterPath}\nFirstAirDate: {FirstAirDate}\nName: {Name}\nDepartment: {Department}\nEpisodeCount: {EpisodeCount}\nFirstCreditAirDate: {FirstCreditAirDate}\nJob: {Job}";
    }
}
