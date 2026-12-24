namespace ArtGallery.ClientApp.Services;

public sealed record ToastMessage(string Message, ToastLevel Level, Guid Id);
