using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record TmdbCreatorViewModel
{
    public TmdbCreatorViewModel(TmdbCreatorDataModel tmdbCreatorDataModel)
    {
        this.TmdbId = tmdbCreatorDataModel.Id;
        this.Name = tmdbCreatorDataModel.Name;
    }
    
    public int TmdbId { get; }
    public string Name { get; }

    public override string ToString()
    {
        return $"TmdbId: {TmdbId}\nName: {Name}";
    }
}
