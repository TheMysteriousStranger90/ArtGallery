using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.Helpers;
using ArtGallery.Infrastructure.ExternalAuth;
using ArtGallery.Infrastructure.Image;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace ArtGallery.Infrastructure.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<CloudinarySettings>(configuration.GetSection("CloudinarySettings"));

        services.AddScoped<IImageService, ImageService>();

        services.Configure<MicrosoftAuthSettings>(configuration.GetSection(MicrosoftAuthSettings.SectionName));
        services.AddHttpClient(MicrosoftIdTokenValidator.HttpClientName,
            client => client.Timeout = TimeSpan.FromSeconds(10));
        // One cache of Microsoft's signing keys for the app; it refreshes them when they rotate.
        services.AddKeyedSingleton<BaseConfigurationManager>(MicrosoftIdTokenValidator.SigningKeysServiceKey,
            (serviceProvider, _) => new ConfigurationManager<OpenIdConnectConfiguration>(
                MicrosoftIdTokenValidator.MetadataAddress,
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever(serviceProvider.GetRequiredService<IHttpClientFactory>()
                    .CreateClient(MicrosoftIdTokenValidator.HttpClientName))));
        services.AddSingleton<IMicrosoftIdTokenValidator, MicrosoftIdTokenValidator>();

        return services;
    }
}
