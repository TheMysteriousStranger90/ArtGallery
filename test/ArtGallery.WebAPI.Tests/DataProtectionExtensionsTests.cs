using ArtGallery.WebAPI.Extensions;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ArtGallery.WebAPI.Tests;

public sealed class DataProtectionExtensionsTests : IDisposable
{
    private readonly string _keysPath =
        Path.Combine(Path.GetTempPath(), "artgallery-dataprotection-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void ConfigureDataProtection_WithKeysPath_PersistsKeyRingToThatDirectory()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[DataProtectionExtensions.KeysPathConfigurationKey] = _keysPath;

        builder.ConfigureDataProtection();
        using var services = builder.Services.BuildServiceProvider();
        services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("ArtGallery.Tests")
            .Protect("payload");

        Directory.GetFiles(_keysPath, "key-*.xml").Should().ContainSingle();
    }

    [Fact]
    public void ConfigureDataProtection_WithoutKeysPath_SetsApplicationName()
    {
        var builder = WebApplication.CreateBuilder();

        builder.ConfigureDataProtection();
        using var services = builder.Services.BuildServiceProvider();
        var options = services.GetRequiredService<IOptions<DataProtectionOptions>>().Value;

        options.ApplicationDiscriminator.Should().Be(DataProtectionExtensions.ApplicationName);
    }

    public void Dispose()
    {
        if (Directory.Exists(_keysPath))
        {
            Directory.Delete(_keysPath, recursive: true);
        }
    }
}
