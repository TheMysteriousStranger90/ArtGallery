using ArtGallery.Application.Specifications;
using FluentAssertions;

namespace ArtGallery.Domain.Tests.Specifications;

public class ArtistSpecParamsTests
{
    [Fact]
    public void ArtistSpecParams_DefaultPageIndex_IsOne()
    {
        var specParams = new ArtistSpecParams();

        specParams.PageIndex.Should().Be(1);
    }

    [Fact]
    public void ArtistSpecParams_DefaultPageSize_IsTen()
    {
        var specParams = new ArtistSpecParams();

        specParams.PageSize.Should().Be(10);
    }

    [Fact]
    public void ArtistSpecParams_PageSize_ClampsToMaximum()
    {
        var specParams = new ArtistSpecParams { PageSize = 200 };

        specParams.PageSize.Should().BeLessThanOrEqualTo(50);
    }

    [Fact]
    public void ArtistSpecParams_DefaultSort_IsLastName()
    {
        var specParams = new ArtistSpecParams();

        specParams.Sort.Should().Be("lastName");
    }

    [Fact]
    public void ArtistSpecParams_Search_NormalisesToLowerCase()
    {
        var specParams = new ArtistSpecParams { Search = "GOGH" };

        specParams.Search.Should().Be("gogh");
    }

    [Fact]
    public void ArtistSpecParams_DefaultNationality_IsNull()
    {
        var specParams = new ArtistSpecParams();

        specParams.Nationality.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void ArtistSpecParams_PageIndexBelowOne_BecomesOne(int pageIndex)
    {
        var specParams = new ArtistSpecParams { PageIndex = pageIndex };

        specParams.PageIndex.Should().Be(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void ArtistSpecParams_PageSizeBelowOne_FallsBackToDefault(int pageSize)
    {
        var specParams = new ArtistSpecParams { PageSize = pageSize };

        specParams.PageSize.Should().Be(10);
    }

    [Fact]
    public void ArtistSpecParams_Skip_IsPageSizeTimesPreviousPages()
    {
        var specParams = new ArtistSpecParams { PageIndex = 3, PageSize = 20 };

        specParams.Skip.Should().Be(40);
    }

    [Fact]
    public void ArtistSpecParams_SkipForHugePageIndex_IsCappedInsteadOfOverflowing()
    {
        var specParams = new ArtistSpecParams { PageIndex = int.MaxValue, PageSize = 50 };

        specParams.Skip.Should().Be(int.MaxValue);
    }

    [Fact]
    public void ArtistSpecParams_NullSearch_BecomesEmpty()
    {
        var specParams = new ArtistSpecParams { Search = null! };

        specParams.Search.Should().BeEmpty();
    }
}
