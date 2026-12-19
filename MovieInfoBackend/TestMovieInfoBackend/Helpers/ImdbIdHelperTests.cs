using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class ImdbIdHelperTests
{
    [Theory]
    [InlineData("tt0111161", true)]
    [InlineData("tt1", true)]
    [InlineData("tt15398776", true)]
    [InlineData("nm0000151", false)]  // a person's
    [InlineData("tt", false)]
    [InlineData("TT0111161", false)]
    [InlineData("tt0111161 ", false)]
    [InlineData("tt0111161\n", false)]
    [InlineData("tt0111161\" . ?s ?p ?o", false)]  // must never get into a Wikidata query
    [InlineData("278", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsTitleId_IsTrueOnlyForTtFollowedByDigits(string? imdbId, bool expected)
    {
        Assert.Equal(expected, ImdbIdHelper.IsTitleId(imdbId));
    }

    [Theory]
    [InlineData("nm0000151", true)]
    [InlineData("nm1", true)]
    [InlineData("tt0111161", false)]  // a title's
    [InlineData("nm", false)]
    [InlineData("NM0000151", false)]
    [InlineData(" nm0000151", false)]
    [InlineData("nm0000151\n", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsPersonId_IsTrueOnlyForNmFollowedByDigits(string? imdbId, bool expected)
    {
        Assert.Equal(expected, ImdbIdHelper.IsPersonId(imdbId));
    }
}
