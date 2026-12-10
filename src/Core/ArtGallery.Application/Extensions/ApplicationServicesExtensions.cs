using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Cache;
using ArtGallery.Application.Mapping;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArtGallery.Application.Extensions;

public static class ApplicationServicesExtensions
{
    public const string AutoMapperLicenseKeyConfigurationKey = "AutoMapper:LicenseKey";

    public static IServiceCollection AddApplicationServices(this IServiceCollection services,
        IConfiguration config)
    {
        services.AddAutoMapper(cfg =>
        {
            // Commercial licence (AutoMapper 15+). The key comes from user-secrets or the
            // AutoMapper__LicenseKey environment variable, never from source. Without it AutoMapper
            // only logs a warning; mapping works the same.
            cfg.LicenseKey = config[AutoMapperLicenseKeyConfigurationKey];
            cfg.AddProfile<ArtistMappingProfile>();
        });
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(AppDomain.CurrentDomain.GetAssemblies()));

        services.AddSingleton<ICacheKeyService, CacheKeyService>();

        return services;
    }
}
