using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.ViewModels;

public record SuggestionViewModel
{
    public SuggestionViewModel(SuggestionDataModel suggestionDataModel)
    {
        this.Image = suggestionDataModel.Image == null ? null : new SuggestionImageViewModel(suggestionDataModel.Image);
        this.ItemID = suggestionDataModel.ItemID;
        this.Name = suggestionDataModel.Name;
        this.SearchType = SearchResultType.GetSearchType(suggestionDataModel.ItemID);
        this.MediaType = this.SearchType == SearchResultType.Person ? null : MediaResultType.GetMediaType(suggestionDataModel.MediaType);
        this.Rank = suggestionDataModel.Rank;
        this.KnownFor = suggestionDataModel.KnownFor;
        this.Year = suggestionDataModel.Year;
        this.Years = suggestionDataModel.Years;
    }

    public SuggestionImageViewModel? Image { get; }
    public string ItemID { get; }
    public string Name { get; }
    public SearchResultType? SearchType { get; }
    public MediaResultType? MediaType { get; }
    public int? Rank { get; }
    public string? KnownFor { get; }
    public int? Year { get; }
    public string? Years { get; }

    public override string ToString()
    {
        return $"Image:\n*****\n{Image}\n*****\nItemID: {ItemID}\nName: {Name}\nSearchType: {SearchType}\nMediaType: {MediaType}\nRank: {Rank}\nKnownFor: {KnownFor}\nYear: {Year}\nYears: {Years}";
    }
}
