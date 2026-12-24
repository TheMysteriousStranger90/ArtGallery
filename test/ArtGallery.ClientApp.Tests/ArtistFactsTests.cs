using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class ArtistFactsTests
{
    [Theory]
    [InlineData("Russian", 1817, 1900, "Russian, 1817–1900")]
    [InlineData("Italian", 1970, null, "Italian, born 1970")]
    [InlineData("", null, 1610, "died 1610")]
    [InlineData(null, null, null, "")]
    public void Describe_UsesOnlyWhatIsKnown(string? nationality, int? born, int? died, string expected)
    {
        ArtistFacts.Describe(nationality, Year(born), Year(died)).Should().Be(expected);
    }

    private static DateTimeOffset? Year(int? year) =>
        year is null ? null : new DateTimeOffset(year.Value, 6, 1, 0, 0, 0, TimeSpan.Zero);
}
