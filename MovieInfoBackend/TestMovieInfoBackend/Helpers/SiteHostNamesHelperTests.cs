using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class SiteHostNamesHelperTests
{
    private static readonly string[] SiteHostNames = ["movieinfo.dev", "*.movieinfo.dev", "*.azurecontainerapps.io"];

    [Theory]
    [InlineData("movieinfo.dev")]
    [InlineData("MovieInfo.DEV")]
    [InlineData("www.movieinfo.dev")]
    [InlineData("a.b.movieinfo.dev")]
    [InlineData("movie-info-prod.blacksand-0123abcd.westus2.azurecontainerapps.io")]
    public void IsSiteHostName_OwnNameOrSubdomain_IsTrue(string host)
    {
        Assert.True(SiteHostNamesHelper.IsSiteHostName(host, SiteHostNames));
    }

    [Theory]
    [InlineData("evil.example.com")]
    [InlineData("movieinfo.dev.evil.example.com")]  // the site's name is only the start of it
    [InlineData("evilmovieinfo.dev")]  // ends like the site's name, but is no subdomain of it
    [InlineData("azurecontainerapps.io")]  // only its subdomains are listed
    [InlineData(".azurecontainerapps.io")]
    [InlineData("172.19.3.2")]
    [InlineData("localhost")]
    [InlineData("")]
    public void IsSiteHostName_AnyOtherName_IsFalse(string host)
    {
        Assert.False(SiteHostNamesHelper.IsSiteHostName(host, SiteHostNames));
    }

    [Fact]
    public void IsSiteHostName_NoSiteHostNames_IsFalse()
    {
        Assert.False(SiteHostNamesHelper.IsSiteHostName("movieinfo.dev", []));
    }
}
