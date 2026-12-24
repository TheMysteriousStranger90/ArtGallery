using ArtGallery.Application.Contracts;
using ArtGallery.Application.Helpers;
using ArtGallery.Application.Models;
using ArtGallery.Application.Specifications;
using ArtGallery.Domain.Entities;
using MediatR;

namespace ArtGallery.Application.Features.Exhibitions.Queries;

public sealed class GetExhibitionsCalendarQueryHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
    : IRequestHandler<GetExhibitionsCalendarQuery, CalendarFile?>
{
    public async Task<CalendarFile?> Handle(GetExhibitionsCalendarQuery request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        // Exhibition dates are whole UTC days.
        var today = now.UtcDateTime.Date;

        var spec = request.ExhibitionId is { } id
            ? new BaseSpecification<Exhibition>(exhibition => exhibition.Id == id)
            : new BaseSpecification<Exhibition>(exhibition => exhibition.EndDate >= today);
        spec.AddInclude(exhibition => exhibition.Museum);
        spec.AddInclude(exhibition => exhibition.Museum.City);
        spec.AddInclude(exhibition => exhibition.Museum.City.Country);
        spec.AddOrderBy(exhibition => exhibition.StartDate);

        var exhibitions = await unitOfWork.ExhibitionRepository.ListAsync(spec, cancellationToken);
        if (request.ExhibitionId is null)
        {
            return new CalendarFile("art-gallery-exhibitions.ics", ExhibitionCalendar.Create(exhibitions, now));
        }

        return exhibitions.Count == 0
            ? null
            : new CalendarFile($"{exhibitions[0].Title}.ics", ExhibitionCalendar.Create(exhibitions, now));
    }
}
