using ArtGallery.ClientApp.Layout;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class SiteSectionsTests
{
    [Theory]
    [InlineData("gallery", SiteSection.Paintings)]
    [InlineData("gallery?currentPage=2&search=artists", SiteSection.Paintings)]
    [InlineData("paintings/1c6aeae0-5c40-4085-8993-7d7b5db21135", SiteSection.Paintings)]
    [InlineData("favorite-paintings", SiteSection.Paintings)]
    [InlineData("Artists", SiteSection.Artists)]
    [InlineData("artists/ec6aeae0-5c40-4085-8993-7d7b5db21124#main", SiteSection.Artists)]
    [InlineData("favorite-artists", SiteSection.Artists)]
    [InlineData("timeline#century-19", SiteSection.Paintings)]
    [InlineData("exhibitions/", SiteSection.Exhibitions)]
    [InlineData("exhibitions/calendar?month=2027-03", SiteSection.Exhibitions)]
    [InlineData("", SiteSection.None)]
    [InlineData("admin/artists/create", SiteSection.None)]
    [InlineData("no-such-page", SiteSection.None)]
    public void FromPath_ReturnsTheSection(string path, SiteSection expected)
    {
        SiteSections.FromPath(path).Should().Be(expected);
    }
}
