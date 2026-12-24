namespace ArtGallery.ClientApp.Services;

public static class ArtistFacts
{
    /// <summary>"Russian, 1817–1900", "Italian, born 1970", or whatever part of it is known.</summary>
    public static string Describe(string? nationality, DateTimeOffset? born, DateTimeOffset? died)
    {
        var years = (born?.Year, died?.Year) switch
        {
            ({ } from, { } to) => $"{from}–{to}",
            ({ } from, null) => $"born {from}",
            (null, { } to) => $"died {to}",
            _ => null
        };

        return string.Join(", ", new[] { nationality, years }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }
}
