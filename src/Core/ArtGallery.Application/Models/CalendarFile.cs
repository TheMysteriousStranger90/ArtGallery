namespace ArtGallery.Application.Models;

/// <summary>An iCalendar file to download or subscribe to.</summary>
public sealed record CalendarFile(string FileName, string Content);
