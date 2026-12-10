using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Museums.Queries;
using MediatR;

namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>
/// Simulates a bug or an infrastructure failure inside <c>GET /api/museums</c>, so tests can observe how
/// the API answers an unhandled exception. Registered only in a dedicated test host.
/// </summary>
public sealed class FailingMuseumsListBehavior : IPipelineBehavior<GetMuseumsListQuery, List<MuseumBriefDto>>
{
    public const string FailureMessage = "Simulated failure: connection string secret=abc";

    public Task<List<MuseumBriefDto>> Handle(GetMuseumsListQuery request,
        RequestHandlerDelegate<List<MuseumBriefDto>> next, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException(FailureMessage);
    }
}
