using System.Security.Claims;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Paintings.Commands;
using ArtGallery.Application.Features.Paintings.Queries;
using ArtGallery.Application.Helpers;
using ArtGallery.Application.Responses;
using ArtGallery.WebAPI.Controllers;
using ArtGallery.WebAPI.Errors;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace ArtGallery.WebAPI.Tests
{
    // Uses a real HybridCache (in-memory): the tests check what the cache does, not how it is called.
    public sealed class PaintingsControllerTests : IDisposable
    {
        private readonly Mock<IMediator> _mockMediator;
        private readonly Mock<ILogger<PaintingsController>> _mockLogger;
        private readonly ServiceProvider _cacheServices;
        private readonly PaintingsController _controller;

        public PaintingsControllerTests()
        {
            _mockMediator = new Mock<IMediator>();
            _mockLogger = new Mock<ILogger<PaintingsController>>();

            var services = new ServiceCollection();
            services.AddHybridCache();
            _cacheServices = services.BuildServiceProvider();

            _controller = new PaintingsController(
                _mockMediator.Object,
                _mockLogger.Object,
                _cacheServices.GetRequiredService<HybridCache>()
            );
        }

        public void Dispose() => _cacheServices.Dispose();

        private void SetupPaintingsList()
        {
            _mockMediator
                .Setup(m => m.Send(It.IsAny<GetPaintingsListQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Pagination<PaintingDto>(1, 9, 1,
                    [new PaintingDto { Id = Guid.NewGuid(), Title = "Starry Night" }]));
        }

        private void VerifyPaintingsListLoaded(int times)
        {
            _mockMediator.Verify(m => m.Send(It.IsAny<GetPaintingsListQuery>(), It.IsAny<CancellationToken>()),
                Times.Exactly(times));
        }

        #region GetPaintings

        [Fact]
        public async Task GetPaintings_SecondCallWithSameFilters_IsServedFromCache()
        {
            // Arrange
            SetupPaintingsList();
            await _controller.GetPaintings(search: "night");

            // Act
            var result = await _controller.GetPaintings(search: "night");

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeAssignableTo<Pagination<PaintingDto>>()
                .Which.Data.Should().ContainSingle(p => p.Title == "Starry Night");
            VerifyPaintingsListLoaded(1);
        }

        [Fact]
        public async Task GetPaintings_WithDifferentFilters_LoadsEachFromDatabase()
        {
            // Arrange
            SetupPaintingsList();
            await _controller.GetPaintings(pageIndex: 1);

            // Act
            await _controller.GetPaintings(pageIndex: 2);

            // Assert
            VerifyPaintingsListLoaded(2);
        }

        [Fact]
        public async Task GetPaintings_FetchesFromDatabase_WhenCacheMiss()
        {
            // Arrange
            var paintingsResult = new Pagination<PaintingDto>(
                pageIndex: 1,
                pageSize: 9,
                count: 2,
                data: new List<PaintingDto>
                {
                    new PaintingDto { Id = Guid.NewGuid(), Title = "Starry Night" },
                    new PaintingDto { Id = Guid.NewGuid(), Title = "Sunflowers" }
                }
            );

            _mockMediator
                .Setup(m => m.Send(It.IsAny<GetPaintingsListQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(paintingsResult);

            // Act
            var result = await _controller.GetPaintings(
                pageIndex: 1,
                pageSize: 9,
                search: "test",
                artistId: Guid.NewGuid(),
                sort: "title");

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            var returnValue = okResult.Value.Should().BeAssignableTo<Pagination<PaintingDto>>().Subject;
            returnValue.Data.Should().HaveCount(2);

            VerifyPaintingsListLoaded(1);
        }

        #endregion

        #region GetPainting

        [Fact]
        public async Task GetPainting_SecondCall_IsServedFromCache()
        {
            // Arrange
            var paintingId = Guid.NewGuid();
            _mockMediator
                .Setup(m => m.Send(It.Is<GetPaintingDetailQuery>(q => q.Id == paintingId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PaintingDetailDto { Id = paintingId, Title = "Starry Night" });
            await _controller.GetPainting(paintingId);

            // Act
            var result = await _controller.GetPainting(paintingId);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeAssignableTo<PaintingDetailDto>().Which.Title.Should().Be("Starry Night");
            _mockMediator.Verify(m => m.Send(It.IsAny<GetPaintingDetailQuery>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetPainting_FetchesFromDatabase_WhenCacheMiss()
        {
            // Arrange
            var paintingId = Guid.NewGuid();
            var paintingDetail = new PaintingDetailDto
            {
                Id = paintingId,
                Title = "Starry Night",
                Description = "A famous painting"
            };

            _mockMediator
                .Setup(m => m.Send(It.Is<GetPaintingDetailQuery>(q => q.Id == paintingId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(paintingDetail);

            // Act
            var result = await _controller.GetPainting(paintingId);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            var returnValue = okResult.Value.Should().BeAssignableTo<PaintingDetailDto>().Subject;
            returnValue.Id.Should().Be(paintingId);

            _mockMediator.Verify(m => m.Send(It.IsAny<GetPaintingDetailQuery>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetPainting_ReturnsNotFoundProblem_WhenPaintingNotFound()
        {
            // Arrange
            var paintingId = Guid.NewGuid();

            _mockMediator
                .Setup(m => m.Send(It.Is<GetPaintingDetailQuery>(q => q.Id == paintingId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((PaintingDetailDto?)null);

            // Act
            var result = await _controller.GetPainting(paintingId);

            // Assert
            var problem = result.Result.Should().BeOfType<ProblemDetailsActionResult>().Subject.Problem;
            problem.Status.Should().Be(StatusCodes.Status404NotFound);
            problem.Extensions["code"].Should().Be("not-found");
        }

        [Fact]
        public async Task GetPainting_WhenPaintingNotFound_DoesNotCacheTheMiss()
        {
            // Arrange
            var paintingId = Guid.NewGuid();
            _mockMediator
                .Setup(m => m.Send(It.Is<GetPaintingDetailQuery>(q => q.Id == paintingId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((PaintingDetailDto?)null);
            await _controller.GetPainting(paintingId);

            // Act
            await _controller.GetPainting(paintingId);

            // Assert
            _mockMediator.Verify(m => m.Send(It.IsAny<GetPaintingDetailQuery>(),
                It.IsAny<CancellationToken>()), Times.Exactly(2));
        }

        #endregion

        #region CreatePainting

        [Fact]
        public async Task CreatePainting_ReturnsCreatedResult_WhenValidCommand()
        {
            // Arrange
            var paintingId = Guid.NewGuid();
            var command = new CreatePaintingCommand
            {
                Title = "New Painting",
                Description = "A new painting",
                ArtistId = Guid.NewGuid()
            };

            var response = new CreatePaintingCommandResponse
            {
                Success = true,
                Painting = new PaintingDto { Id = paintingId, Title = "New Painting" }
            };

            _mockMediator
                .Setup(m => m.Send(command, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            SetupPaintingsList();
            await _controller.GetPaintings();

            // Act
            var result = await _controller.CreatePainting(command);

            // Assert
            var createdAtResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
            createdAtResult.ActionName.Should().Be(nameof(PaintingsController.GetPainting));
            createdAtResult.RouteValues["id"].Should().Be(paintingId);

            var returnValue = createdAtResult.Value.Should().BeAssignableTo<PaintingDto>().Subject;
            returnValue.Id.Should().Be(paintingId);

            // The cached list was dropped: the next read goes to the database again.
            await _controller.GetPaintings();
            VerifyPaintingsListLoaded(2);
        }

        [Fact]
        public async Task CreatePainting_ReturnsValidationProblem_WhenInvalidCommand()
        {
            // Arrange
            var command = new CreatePaintingCommand
            {
                // Missing required fields
            };

            var response = new CreatePaintingCommandResponse().ValidationFailed(["Title is required"]);

            _mockMediator
                .Setup(m => m.Send(command, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            // Act
            var result = await _controller.CreatePainting(command);

            // Assert
            var problem = result.Result.Should().BeOfType<ProblemDetailsActionResult>().Subject.Problem;
            problem.Status.Should().Be(StatusCodes.Status400BadRequest);
            problem.Extensions["code"].Should().Be("validation-failed");
            problem.Should().BeAssignableTo<HttpValidationProblemDetails>()
                .Which.Errors["Validation"].Should().Contain("Title is required");
        }

        #endregion

        #region UpdatePainting

        [Fact]
        public async Task UpdatePainting_ReturnsOkResult_WhenValidCommand()
        {
            // Arrange
            var paintingId = Guid.NewGuid();
            var command = new UpdatePaintingCommand
            {
                Id = paintingId,
                Title = "Updated Painting",
                Description = "An updated painting"
            };

            var response = new UpdatePaintingCommandResponse
            {
                Success = true,
                Painting = new PaintingDto { Id = paintingId, Title = "Updated Painting" }
            };

            _mockMediator
                .Setup(m => m.Send(command, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            SetupPaintingsList();
            await _controller.GetPaintings();

            // Act
            var result = await _controller.UpdatePainting(paintingId, command);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            var returnValue = okResult.Value.Should().BeAssignableTo<PaintingDto>().Subject;
            returnValue.Id.Should().Be(paintingId);

            await _controller.GetPaintings();
            VerifyPaintingsListLoaded(2);
        }

        [Fact]
        public async Task UpdatePainting_ReturnsBadRequestProblem_WhenIdMismatch()
        {
            // Arrange
            var paintingId = Guid.NewGuid();
            var differentId = Guid.NewGuid();
            var command = new UpdatePaintingCommand { Id = differentId, Title = "Updated Painting" };

            // Act
            var result = await _controller.UpdatePainting(paintingId, command);

            // Assert
            var problem = result.Result.Should().BeOfType<ProblemDetailsActionResult>().Subject.Problem;
            problem.Status.Should().Be(StatusCodes.Status400BadRequest);
            problem.Extensions["code"].Should().Be("bad-request");
        }

        [Fact]
        public async Task UpdatePainting_ReturnsNotFoundProblem_WhenPaintingNotFound()
        {
            // Arrange
            var paintingId = Guid.NewGuid();
            var command = new UpdatePaintingCommand { Id = paintingId, Title = "Updated Painting" };

            var response = new UpdatePaintingCommandResponse().NotFound($"Painting with ID {paintingId} not found.");

            _mockMediator
                .Setup(m => m.Send(command, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            // Act
            var result = await _controller.UpdatePainting(paintingId, command);

            // Assert
            var problem = result.Result.Should().BeOfType<ProblemDetailsActionResult>().Subject.Problem;
            problem.Status.Should().Be(StatusCodes.Status404NotFound);
            problem.Extensions["code"].Should().Be("not-found");
        }

        #endregion

        #region DeletePainting

        [Fact]
        public async Task DeletePainting_ReturnsOkResult_WhenValidId()
        {
            // Arrange
            var paintingId = Guid.NewGuid();

            var response = new DeletePaintingCommandResponse
            {
                Success = true,
                Message = "Painting deleted successfully"
            };

            _mockMediator
                .Setup(m => m.Send(It.Is<DeletePaintingCommand>(c => c.Id == paintingId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            SetupPaintingsList();
            await _controller.GetPaintings();

            // Act
            var result = await _controller.DeletePainting(paintingId);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
            await _controller.GetPaintings();
            VerifyPaintingsListLoaded(2);
        }

        [Fact]
        public async Task DeletePainting_ReturnsNotFoundProblem_WhenPaintingNotFound()
        {
            // Arrange
            var paintingId = Guid.NewGuid();

            var response = new DeletePaintingCommandResponse().NotFound($"Painting with ID {paintingId} not found.");

            _mockMediator
                .Setup(m => m.Send(It.Is<DeletePaintingCommand>(c => c.Id == paintingId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            // Act
            var result = await _controller.DeletePainting(paintingId);

            // Assert
            var problem = result.Should().BeOfType<ProblemDetailsActionResult>().Subject.Problem;
            problem.Status.Should().Be(StatusCodes.Status404NotFound);
            problem.Extensions["code"].Should().Be("not-found");
        }

        #endregion

        #region UserFavorites

        [Fact]
        public async Task AddPaintingToFavorites_ReturnsOkResult_WhenValidCommand()
        {
            // Arrange
            var paintingId = Guid.NewGuid();
            var userId = "user123";

            // Setup user claims
            var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, userId) };
            var identity = new ClaimsIdentity(claims);
            var claimsPrincipal = new ClaimsPrincipal(identity);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var response = new AddPaintingToFavoriteCommandResponse
            {
                Success = true,
                IsFavorite = true,
                Message = "Painting added to favorites"
            };

            _mockMediator
                .Setup(m => m.Send(
                    It.Is<AddPaintingToFavoriteCommand>(c => c.UserId == userId && c.PaintingId == paintingId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            // Act
            var result = await _controller.AddPaintingToFavorites(paintingId);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;

            // Convert to serialized JSON to avoid dynamic binding issues
            var json = System.Text.Json.JsonSerializer.Serialize(okResult.Value);
            var resultObj = System.Text.Json.JsonSerializer
                .Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(json);

            resultObj.Should().ContainKey("isFavorite");
            resultObj["isFavorite"].GetBoolean().Should().BeTrue();
        }

        [Fact]
        public async Task GetFavoritePaintings_ReturnsOkResult_WithUserFavorites()
        {
            // Arrange
            var userId = "user123";

            // Setup user claims
            var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, userId) };
            var identity = new ClaimsIdentity(claims);
            var claimsPrincipal = new ClaimsPrincipal(identity);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var response = new UserFavoritePaintingsResponse
            {
                Success = true,
                Count = 2,
                FavoritePaintings = new List<PaintingDto>
                {
                    new PaintingDto { Id = Guid.NewGuid(), Title = "Starry Night" },
                    new PaintingDto { Id = Guid.NewGuid(), Title = "Sunflowers" }
                }
            };

            _mockMediator
                .Setup(m => m.Send(It.Is<GetUserFavoritePaintingsQuery>(q => q.UserId == userId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            // Act
            var result = await _controller.GetFavoritePaintings();

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            var returnValue = okResult.Value.Should().BeAssignableTo<UserFavoritePaintingsResponse>().Subject;
            returnValue.Count.Should().Be(2);
            returnValue.FavoritePaintings.Should().HaveCount(2);
        }

        #endregion
    }
}
