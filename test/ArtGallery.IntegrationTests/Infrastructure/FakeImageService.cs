using System.Collections.Concurrent;
using ArtGallery.Application.Contracts.Infrastructure;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;

namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>Replaces Cloudinary: every upload gets its own URL with its kind, and deletions are remembered.</summary>
public sealed class FakeImageService : IImageService
{
    private readonly ConcurrentBag<string> _deletedPublicIds = [];

    public IReadOnlyCollection<string> DeletedPublicIds => _deletedPublicIds;

    public Task<ImageUploadResult> AddImageAsync(IFormFile file, ImageKind kind)
    {
        var publicId = $"{kind}/{Guid.NewGuid():N}";
        return Task.FromResult(new ImageUploadResult
        {
            PublicId = publicId,
            SecureUrl = new Uri($"https://images.test/{publicId}")
        });
    }

    public Task<DeletionResult> DeleteImageAsync(string publicId)
    {
        _deletedPublicIds.Add(publicId);
        return Task.FromResult(new DeletionResult { Result = "ok" });
    }
}
