namespace ArtGallery.ClientApp.Services;

/// <param name="Title">The question, e.g. "Delete this exhibition?".</param>
/// <param name="Message">What happens after the user agrees.</param>
/// <param name="ConfirmText">The action, named as on the button that opened the dialog.</param>
public sealed record ConfirmRequest(string Title, string Message, string ConfirmText);
