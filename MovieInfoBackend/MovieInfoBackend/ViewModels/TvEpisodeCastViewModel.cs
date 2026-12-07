using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record TvEpisodeCastViewModel
{    
    public TvEpisodeCastViewModel(TmdbTvEpisodeCreditsCastDataModel tmdbTvEpisodeCreditsCastDataModel,
                                  Guid? testGuid = null)
    {
        this.ID = testGuid ?? Guid.NewGuid();
        this.TmdbId = tmdbTvEpisodeCreditsCastDataModel.Id;
        this.Name = tmdbTvEpisodeCreditsCastDataModel.Name;
        this.OriginalName = tmdbTvEpisodeCreditsCastDataModel.OriginalName;
        this.ProfilePath = tmdbTvEpisodeCreditsCastDataModel.ProfilePath;
        this.Character = tmdbTvEpisodeCreditsCastDataModel.Character;
        this.BilledOrder = tmdbTvEpisodeCreditsCastDataModel.Order;
    }

    public Guid ID { get; }
    public int TmdbId { get; }
    public string Name { get; }
    public string OriginalName { get; }
    public string? ProfilePath { get; }
    public string Character { get; }
    public int BilledOrder { get; }

    public override string ToString()
    {
        return $"ID: {ID}\nTmdbId: {TmdbId}\nName: {Name}\nOriginalName: {OriginalName}\nProfilePath: {ProfilePath}\nCharacter: {Character}\nBilledOrder: {BilledOrder}";
    }
}
