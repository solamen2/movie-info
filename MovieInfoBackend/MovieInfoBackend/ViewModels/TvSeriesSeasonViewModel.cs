using System.Globalization;

namespace MovieInfoBackend.DataModels;

public record TvSeriesSeasonViewModel
{
    // NOTE: This exists at the series level; TvSeasonViewModel is shown after selecting a single season
    public TvSeriesSeasonViewModel(TmdbTvSeasonDataModel tmdbTvSeasonDataModel,
                                   Guid? testGuid = null)
    {
        this.ID = testGuid ?? Guid.NewGuid();
        string? firstAirDateString = tmdbTvSeasonDataModel.AirDate;
        if (String.IsNullOrWhiteSpace(firstAirDateString) || firstAirDateString == "N/A")
        {
            this.FirstAirDate = null;
        }
        else
        {
            this.FirstAirDate = DateOnly.ParseExact(firstAirDateString, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        this.EpisodeCount = tmdbTvSeasonDataModel.EpisodeCount;
        this.Name = tmdbTvSeasonDataModel.Name;
        this.Overview = tmdbTvSeasonDataModel.Overview;
        this.PosterPath = tmdbTvSeasonDataModel.PosterPath;
        this.SeasonNumber = tmdbTvSeasonDataModel.SeasonNumber;
    }
    
    public Guid ID { get; }
    public DateOnly? FirstAirDate { get; }
    public int EpisodeCount { get; }
    public string Name { get; }
    public string Overview { get; }
    public string? PosterPath { get; }
    public int SeasonNumber { get; }

    public override string ToString()
    {
        return $"ID: {ID}\nFirstAirDate: {FirstAirDate:MM/dd/yyy}\nEpisodeCount: {EpisodeCount}\nName: {Name}\nOverview: {Overview}\nPosterPath: {PosterPath}\nSeasonNumber: {SeasonNumber}";
    }

}