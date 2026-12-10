using Microsoft.AspNetCore.DataProtection;
using Serilog;

namespace ArtGallery.WebAPI.Extensions;

public static class DataProtectionExtensions
{
    public const string ApplicationName = "ArtGalleryAPI";
    public const string KeysPathConfigurationKey = "DataProtection:KeysPath";

    /// <summary>
    /// Registers Data Protection for the API. When <c>DataProtection:KeysPath</c> is set, the key ring is
    /// persisted to that directory (it is created on first write); otherwise the ASP.NET Core default
    /// key location for the current user and platform is used.
    /// </summary>
    public static void ConfigureDataProtection(this WebApplicationBuilder builder)
    {
        var dataProtection = builder.Services.AddDataProtection()
            .SetApplicationName(ApplicationName);

        var keysPath = builder.Configuration[KeysPathConfigurationKey];

        if (string.IsNullOrWhiteSpace(keysPath))
        {
            Log.Information("{ConfigurationKey} is not set; using the default Data Protection key location",
                KeysPathConfigurationKey);
            return;
        }

        dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

        Log.Information("Data Protection keys are persisted to {KeysPath}", keysPath);
    }
}
