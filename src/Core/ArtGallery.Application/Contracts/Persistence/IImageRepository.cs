using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

public interface IImageRepository
{
    void RemoveArtistImage(ArtistImage image);
    void RemovePaintingImage(PaintingImage image);
}
