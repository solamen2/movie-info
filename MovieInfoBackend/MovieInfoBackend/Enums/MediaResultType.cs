using MovieInfoBackend.Helpers;

namespace MovieInfoBackend.Enums;

// NOTE: Yeah, not technically an enum, but I wanted the string mapping to the IMDB API and it's very similar; if the mapped values didn't have spaces, it would work fine as enum


public class MediaResultType
{
    private MediaResultType(string value) { Value = value; }

    public string Value { get; }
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
        return mediaType switch  // From IMDB
        {
            "movie" => Movie,
            "tvSeries" => TVSeries,
            "tvMiniSeries" => TVMiniSeries,
            "tvMovie" => TVMovie,
            "tvEpisode" => TVEpisode,  // NOTE: Does not seem to be used in IMDB's suggestion API
            "tvSpecial" => TVSpecial,
            "tvShort" => TVShort,
            "short" => ShortFilm,
            "videoGame" => VideoGame,
            "video" => Video,
            "musicVideo" => MusicVideo,
            "podcastEpisode" => PodcastEpisode,  // NOTE: Does not seem to be used in IMDB's suggestion API
            "podcastSeries" => PodcastSeries,
            _ => Invalid(mediaType),
        };
    }

    private static MediaResultType? Invalid(string? mediaType)
    {
        AppLog.Here().Warning($"Media result type is invalid: '{mediaType}'.");
        return null;
    }
}