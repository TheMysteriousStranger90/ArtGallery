namespace ArtGallery.ClientApp.Services;

/// <summary>The part of an exhibition that falls into one week of the calendar.</summary>
/// <param name="Exhibition">The exhibition.</param>
/// <param name="Column">First day, from 1 (Monday) to 7.</param>
/// <param name="Span">Number of days.</param>
/// <param name="Lane">Row under the day numbers, from 1. Bars in one lane never overlap.</param>
/// <param name="StartsHere">False when the exhibition began in an earlier week.</param>
/// <param name="EndsHere">False when it goes on in the next week.</param>
public sealed record CalendarBar(
    ExhibitionDto Exhibition,
    int Column,
    int Span,
    int Lane,
    bool StartsHere,
    bool EndsHere);
