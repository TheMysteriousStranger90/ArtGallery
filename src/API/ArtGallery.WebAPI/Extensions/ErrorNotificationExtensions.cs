using ArtGallery.WebAPI.Errors;

namespace ArtGallery.WebAPI.Extensions;

public static class ErrorNotificationExtensions
{
    public static IServiceCollection AddErrorNotifier(this IServiceCollection services)
    {
        services.AddHttpClient(ErrorNotifier.HttpClientName,
            client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddSingleton<IErrorNotifier, ErrorNotifier>();
        return services;
    }
}
