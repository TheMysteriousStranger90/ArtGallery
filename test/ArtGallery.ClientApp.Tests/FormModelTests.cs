using System.ComponentModel.DataAnnotations;
using ArtGallery.ClientApp.Services;
using ArtGallery.ClientApp.ViewModels;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;

namespace ArtGallery.ClientApp.Tests;

/// <summary>The forms check what the API checks, so a mistake shows next to its field before saving.</summary>
public sealed class FormModelTests
{
    [Fact]
    public void Painting_WithOnlyRequiredFields_IsValid()
    {
        Errors(ValidPainting()).Should().BeEmpty();
    }

    [Fact]
    public void Painting_FromTheFuture_IsRejected()
    {
        var painting = ValidPainting();
        painting.CreationYear = 2027;

        Errors(painting).Should().Equal("The year cannot be in the future.");
    }

    [Fact]
    public void Painting_LongerThanTheColumn_IsRejected()
    {
        var painting = ValidPainting();
        painting.Description = new string('a', 2001);

        Errors(painting).Should().Equal("Use at most 2000 characters.");
    }

    [Fact]
    public void Artist_WithOnlyTheName_IsValid()
    {
        Errors(new ArtistFormModel { FirstName = "Only", LastName = "Name" }).Should().BeEmpty();
    }

    [Theory]
    [InlineData("Painter.", null, "Write the full biography, or clear the other biography fields.")]
    [InlineData(null, "Painted a lot.", "Write a short description, or clear the other biography fields.")]
    public void Artist_WithHalfABiography_IsRejected(string? summary, string? content, string expected)
    {
        Errors(new ArtistFormModel
        {
            FirstName = "Half",
            LastName = "Biography",
            BiographyShortDescription = summary,
            BiographyContent = content
        }).Should().Equal(expected);
    }

    [Fact]
    public void Artist_WhoDiedBeforeBirth_IsRejected()
    {
        Errors(new ArtistFormModel
        {
            FirstName = "Wrong",
            LastName = "Dates",
            BirthDate = Day(1900, 1, 1),
            DeathDate = Day(1850, 1, 1)
        }).Should().Equal("The date of death must be after the date of birth.");
    }

    [Fact]
    public void Exhibition_NeedsAPlaceAndAValidPeriod()
    {
        var exhibition = new ExhibitionFormModel
        {
            Title = "Title",
            Description = "Description",
            StartDate = new DateTime(2027, 3, 3),
            EndDate = new DateTime(2027, 3, 1)
        };

        Errors(exhibition).Should().BeEquivalentTo(
            "The exhibition cannot end before it starts.",
            "Choose a museum or enter the address of another venue.");
    }

    /// <summary>
    /// The API keeps dates without a zone: midnight in the browser's zone would become the previous day on
    /// a server that runs in UTC.
    /// </summary>
    [Fact]
    public void Exhibition_SendsItsDatesAsUtcMidnight()
    {
        var exhibition = new ExhibitionFormModel
        {
            StartDate = new DateTime(2027, 3, 3),
            EndDate = new DateTime(2027, 6, 12)
        };

        exhibition.ToCreateCommand().StartDate.Should().Be(new DateTimeOffset(2027, 3, 3, 0, 0, 0, TimeSpan.Zero));
        exhibition.ToUpdateCommand(Guid.NewGuid()).EndDate.Should()
            .Be(new DateTimeOffset(2027, 6, 12, 0, 0, 0, TimeSpan.Zero));
    }

    [Theory]
    [InlineData("secret", false)]
    [InlineData("Secret", false)]
    [InlineData("Secret1", true)]
    public void Register_ChecksThePasswordRulesOfTheApi(string password, bool valid)
    {
        var errors = Errors(new RegisterViewModel
        {
            FirstName = "New",
            LastName = "Visitor",
            Email = "new@example.com",
            Password = password,
            ConfirmPassword = password,
            AcceptTerms = true
        });

        errors.Should().HaveCount(valid ? 0 : 1);
    }

    [Fact]
    public void PaintingFrom_WithTags_KeepsThemSelected()
    {
        var tag = Guid.NewGuid();
        var painting = new PaintingDetailDto { Tags = [new PaintingTagDto { TagId = tag, Name = "Sea" }] };

        PaintingFormModel.From(painting).TagIds.Should().Equal(tag);
    }

    private static PaintingFormModel ValidPainting() => new()
    {
        Title = "Title",
        Description = "Description",
        CreationYear = 1900,
        Medium = "Oil on canvas",
        PaintType = PaintType._0,
        ArtistId = Guid.NewGuid()
    };

    private static DateTimeOffset Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, TimeSpan.Zero);

    private static List<string?> Errors(object model)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero));
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model, new ClockOnly(clock), items: null), results,
            validateAllProperties: true);
        return results.ConvertAll(result => result.ErrorMessage);
    }

    private sealed class ClockOnly(TimeProvider clock) : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(TimeProvider) ? clock : null;
    }
}
