using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;

namespace ArtGallery.Application.Contracts.Infrastructure;

public interface IImageService
{
    Task<ImageUploadResult> AddImageAsync(IFormFile file, ImageKind kind);
    Task<DeletionResult> DeleteImageAsync(string publicId);
}
