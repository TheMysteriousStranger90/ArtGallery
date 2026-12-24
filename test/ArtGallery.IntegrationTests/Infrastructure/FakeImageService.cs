using System.Collections.Concurrent;
using ArtGallery.Application.Contracts.Infrastructure;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;

namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>Replaces Cloudinary: every upload gets its own URL, and deletions are remembered.</summary>
public sealed class FakeImageService : IImageService
{
    private readonly ConcurrentBag<string> _deletedPublicIds = [];

    public IReadOnlyCollection<string> DeletedPublicIds => _deletedPublicIds;

    public Task<ImageUploadResult> AddImageAsync(IFormFile file)
    {
        var publicId = $"fake/{Guid.NewGuid():N}";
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
