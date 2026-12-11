using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Domain.Entities;
using ArtGallery.Persistence.Context;

namespace ArtGallery.Persistence.Repositories;

public class ImageRepository : IImageRepository
{
    private readonly ArtGalleryDbContext _context;

    public ImageRepository(ArtGalleryDbContext context)
    {
        _context = context;
    }

    public void RemoveArtistImage(ArtistImage image)
    {
        _context.ArtistImages.Remove(image);
    }

    public void RemovePaintingImage(PaintingImage image)
    {
        _context.PaintingImages.Remove(image);
    }
}
