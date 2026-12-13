using MovieInfoBackend.Helpers;

namespace MovieInfoBackend.Enums;

public enum SearchResultType
{
    Person,
    Media
}

public static class SearchResultTypeExtensions
{
    extension(SearchResultType searchResultType)
    {
        public static SearchResultType? GetSearchType(string? itemId)
        {
            if (String.IsNullOrWhiteSpace(itemId))
            {
                throw new ArgumentException("Item ID is null, empty, or whitespace!");
            }

            // From IMDB 
            if (itemId.StartsWith("nm", StringComparison.Ordinal))
            {
                return SearchResultType.Person;
            }
            else if (itemId.StartsWith("tt", StringComparison.Ordinal))
            {
                return SearchResultType.Media;
            }
            else
            {
                AppLog.Here().Warning("Item id has invalid prefix: '" + itemId + "'.");
                return null;
            }
        }
    }
}