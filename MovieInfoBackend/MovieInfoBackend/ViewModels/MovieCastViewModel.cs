using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record MovieCastViewModel
{    
    public MovieCastViewModel(TmdbMovieCastDataModel movieCastDataModel,
                              Guid? testGuid = null)
    {
        this.ID = testGuid ?? Guid.NewGuid();
        this.TmdbId = movieCastDataModel.Id;
        this.Name = movieCastDataModel.Name;
        this.OriginalName = movieCastDataModel.OriginalName;
        this.ProfilePath = movieCastDataModel.ProfilePath;
        this.Character = movieCastDataModel.Character;
        this.BilledOrder = movieCastDataModel.Order;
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
