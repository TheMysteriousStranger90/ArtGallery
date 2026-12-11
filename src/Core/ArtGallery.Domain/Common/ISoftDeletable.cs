namespace ArtGallery.Domain.Common;

/// <summary>
/// An entity that is never removed from the database: deleting it sets <see cref="IsDeleted"/>, and the
/// global query filters hide it and the rows that only point at it.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
}
