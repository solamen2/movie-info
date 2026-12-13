using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class RequestTextHelperTests
{
    [Theory]
    [InlineData("tt0111161", "tt0111161")]
    [InlineData("the matrix", "the matrix")]
    [InlineData("tt01\n[12:00:00 ERR] forged entry", "tt01[12:00:00 ERR] forged entry")]
    [InlineData("a\r\nb\rc\nd", "abcd")]
    [InlineData("", "")]
    public void WithoutLineBreaks_RemovesEveryLineBreak_AndNothingElse(string text, string expected)
    {
        // Act
        string actual = RequestTextHelper.WithoutLineBreaks(text);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void WithoutLineBreaks_ReturnsNull_ForNull()
    {
        // Act
        string? actual = RequestTextHelper.WithoutLineBreaks(null);

        // Assert
        Assert.Null(actual);
    }
}
