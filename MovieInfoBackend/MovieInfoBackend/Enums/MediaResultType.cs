using MovieInfoBackend.Helpers;

namespace MovieInfoBackend.Enums;

// NOTE: Yeah, not technically an enum, but I wanted the string mapping to the IMDB API and it's very similar; if the mapped values didn't have spaces, it would work fine as enum


public class MediaResultType
{
    private MediaResultType(string value) { Value = value; }

    public string Value { get; private set; }
    public static MediaResultType Movie => new("Movie");
    public static MediaResultType TVSeries => new("TV Series");
    public static MediaResultType TVMiniSeries => new("TV Mini Series");
    public static MediaResultType TVMovie => new("TV Movie");
    public static MediaResultType TVEpisode => new("TV Episode");
    public static MediaResultType TVSpecial => new("TV Special");
    public static MediaResultType TVShort => new("TV Short");
    public static MediaResultType ShortFilm => new("Short");
    public static MediaResultType VideoGame => new("Video Game");
    public static MediaResultType Video => new("Video");
    public static MediaResultType MusicVideo => new("Music Video");
    public static MediaResultType PodcastEpisode => new("Podcast Episode");
    public static MediaResultType PodcastSeries => new("Podcast Series");

    public override string ToString()
    {
        return Value;
    }

    public static MediaResultType? GetMediaType(string? mediaType)
    {
        switch (mediaType)  // From IMDB 
        {
            case "movie":
                return Movie;
            case "tvSeries":
                return TVSeries;
            case "tvMiniSeries":
                return TVMiniSeries;
            case "tvMovie":
                return TVMovie;
            case "tvEpisode":  // NOTE: Does not seem to be used in IMDB's suggestion API
                return TVEpisode;
            case "tvSpecial":
                return TVSpecial;
            case "tvShort":
                return TVShort;
            case "short":
                return ShortFilm;
            case "videoGame":
                return VideoGame;
            case "video":
                return Video;
            case "musicVideo":
                return MusicVideo;
            case "podcastEpisode":
                return PodcastEpisode;  // NOTE: Does not seem to be used in IMDB's suggestion API
            case "podcastSeries":
                return PodcastSeries;
            default:
                {
                    AppLog.Here().Warning("Media result type is invalid: '" + mediaType + "'.");
                    return null;
                }
        }
    }
}