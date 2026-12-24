using ArtGallery.Application.Models;
using MediatR;

namespace ArtGallery.Application.Features.Exhibitions.Queries;

/// <summary>
/// Returns the calendar file of one exhibition, or of all that have not ended when no id is given;
/// <c>null</c> when the exhibition does not exist.
/// </summary>
public sealed record GetExhibitionsCalendarQuery(Guid? ExhibitionId = null) : IRequest<CalendarFile?>;
