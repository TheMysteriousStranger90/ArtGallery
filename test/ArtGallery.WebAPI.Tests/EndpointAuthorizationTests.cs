using System.Reflection;
using ArtGallery.WebAPI.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace ArtGallery.WebAPI.Tests;

public sealed class EndpointAuthorizationTests
{
    [Fact]
    public void ControllerActions_Always_DeclareAuthorizationExplicitly()
    {
        var controllerTypes = typeof(ArtistsController).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsSubclassOf(typeof(ControllerBase)));

        var actionsWithoutAuthorization = controllerTypes
            .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(method => method.GetCustomAttributes<HttpMethodAttribute>().Any())
            .Where(method => !DeclaresAuthorization(method) && !DeclaresAuthorization(method.DeclaringType!))
            .Select(method => $"{method.DeclaringType!.Name}.{method.Name}")
            .ToList();

        actionsWithoutAuthorization.Should().BeEmpty(
            "every endpoint must state [Authorize] or [AllowAnonymous] explicitly");
    }

    private static bool DeclaresAuthorization(MemberInfo member)
    {
        return member.GetCustomAttributes(inherit: true)
            .Any(attribute => attribute is IAuthorizeData or IAllowAnonymous);
    }
}
