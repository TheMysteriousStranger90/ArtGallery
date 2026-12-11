using ArtGallery.Application.Specifications;
using FluentAssertions;

namespace ArtGallery.Domain.Tests.Specifications;

public class PaintingSpecParamsTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PaintingSpecParams_PageIndexBelowOne_BecomesOne(int pageIndex)
    {
        var specParams = new PaintingSpecParams { PageIndex = pageIndex };

        specParams.PageIndex.Should().Be(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void PaintingSpecParams_PageSizeBelowOne_FallsBackToDefault(int pageSize)
    {
        var specParams = new PaintingSpecParams { PageSize = pageSize };

        specParams.PageSize.Should().Be(9);
    }

    [Fact]
    public void PaintingSpecParams_PageSizeAboveMaximum_IsCapped()
    {
        var specParams = new PaintingSpecParams { PageSize = 500 };

        specParams.PageSize.Should().Be(50);
    }

    [Fact]
    public void PaintingSpecParams_SkipForHugePageIndex_IsCappedInsteadOfOverflowing()
    {
        var specParams = new PaintingSpecParams { PageIndex = int.MaxValue, PageSize = 50 };

        specParams.Skip.Should().Be(int.MaxValue);
    }
}
