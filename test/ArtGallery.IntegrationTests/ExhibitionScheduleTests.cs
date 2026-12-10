using ArtGallery.Domain.Entities;
using ArtGallery.IntegrationTests.Infrastructure;
using ArtGallery.Persistence.Context;
using ArtGallery.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ArtGallery.IntegrationTests;

/// <summary>
/// Current, upcoming and past exhibitions depend on "today": the repository gets a fake clock, the
/// queries run against the real SQL Server. The dates are far in the future, so the seeded
/// exhibitions never mix with the ones these tests create.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class ExhibitionScheduleTests(ArtGalleryApiFactory factory)
{
    private static readonly DateTimeOffset Today = new(2100, 6, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ExhibitionQueries_SplitExhibitionsByTodaysDate()
    {
        await using var scenario = await Scenario.CreateAsync(factory);
        var clock = new FakeTimeProvider(Today);
        var repository = new ExhibitionRepository(scenario.Context, clock);

        var current = await repository.GetCurrentExhibitionsAsync(CancellationToken.None);
        var upcoming = await repository.GetUpcomingExhibitionsAsync(CancellationToken.None);
        var past = await repository.GetPastExhibitionsAsync(CancellationToken.None);

        scenario.Pick(current).Should().Equal(scenario.EndsToday);
        scenario.Pick(upcoming).Should().Equal(scenario.StartsTomorrow);
        scenario.Pick(past).Should().Equal(scenario.EndedYesterday);
    }

    [Fact]
    public async Task ExhibitionQueries_AfterOneDay_MoveExhibitionsAlong()
    {
        await using var scenario = await Scenario.CreateAsync(factory);
        var clock = new FakeTimeProvider(Today);
        var repository = new ExhibitionRepository(scenario.Context, clock);

        clock.Advance(TimeSpan.FromDays(1));
        var current = await repository.GetCurrentExhibitionsAsync(CancellationToken.None);
        var past = await repository.GetPastExhibitionsAsync(CancellationToken.None);

        scenario.Pick(current).Should().Equal(scenario.StartsTomorrow);
        scenario.Pick(past).Should().BeEquivalentTo([scenario.EndedYesterday, scenario.EndsToday]);
    }

    private sealed class Scenario : IAsyncDisposable
    {
        private readonly AsyncServiceScope _scope;
        private readonly List<Exhibition> _exhibitions;

        private Scenario(AsyncServiceScope scope, ArtGalleryDbContext context, List<Exhibition> exhibitions)
        {
            _scope = scope;
            Context = context;
            _exhibitions = exhibitions;
        }

        public ArtGalleryDbContext Context { get; }
        public Guid EndedYesterday => _exhibitions[0].Id;
        public Guid EndsToday => _exhibitions[1].Id;
        public Guid StartsTomorrow => _exhibitions[2].Id;

        public static async Task<Scenario> CreateAsync(ArtGalleryApiFactory factory)
        {
            var scope = factory.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ArtGalleryDbContext>();
            var today = Today.UtcDateTime.Date;

            List<Exhibition> exhibitions =
            [
                NewExhibition(today.AddDays(-30), today.AddDays(-1)),
                NewExhibition(today.AddDays(-10), today),
                NewExhibition(today.AddDays(1), today.AddDays(20))
            ];
            context.Exhibitions.AddRange(exhibitions);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            return new Scenario(scope, context, exhibitions);
        }

        /// <summary>Keeps only this scenario's exhibitions, in the order the query returned them.</summary>
        public IEnumerable<Guid> Pick(IEnumerable<Exhibition> result)
        {
            var mine = _exhibitions.Select(e => e.Id).ToHashSet();
            return result.Select(e => e.Id).Where(mine.Contains);
        }

        public async ValueTask DisposeAsync()
        {
            var ids = _exhibitions.Select(e => e.Id).ToList();
            await Context.Exhibitions.Where(e => ids.Contains(e.Id)).ExecuteDeleteAsync();
            await _scope.DisposeAsync();
        }

        private static Exhibition NewExhibition(DateTime start, DateTime end)
        {
            return new Exhibition
            {
                Id = Guid.NewGuid(),
                Title = $"Schedule test {Guid.NewGuid():N}",
                Description = "Created by the exhibition schedule tests.",
                StartDate = start,
                EndDate = end,
                ExternalVenueAddress = "1 Test Street"
            };
        }
    }
}
