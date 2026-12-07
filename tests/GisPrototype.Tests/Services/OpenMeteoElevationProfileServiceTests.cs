using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture;
using FluentAssertions;
using GisPrototype.Models;
using GisPrototype.Services;
using Moq;
using Moq.Protected;
using Xunit;

namespace GisPrototype.Tests.Services;

/// <summary>
/// Unit tests for <see cref="OpenMeteoElevationProfileService"/>.
/// Follows Microsoft unit testing guidelines:
/// - Test class named after the class under test with "Tests" suffix
/// - Test methods named using "MethodName_Scenario_ExpectedBehavior" pattern
/// - Uses AutoFixture with AutoMoq for test data generation
/// - Uses FluentAssertions for readable assertions
/// - Mocks HttpClient using HttpMessageHandler
/// </summary>
public class OpenMeteoElevationProfileServiceTests
{
    private readonly IFixture _fixture;
    private readonly Mock<HttpMessageHandler> _mockHttpHandler;
    private readonly HttpClient _httpClient;
    private readonly OpenMeteoElevationProfileService _service;

    public OpenMeteoElevationProfileServiceTests()
    {
        _fixture = new Fixture().Customize(new global::AutoFixture.AutoMoq.AutoMoqCustomization());
        _fixture.Register<GeoCoordinate>(() => new GeoCoordinate(
            _fixture.Create<double>() % 181 - 90,
            _fixture.Create<double>() % 361 - 180));
        _mockHttpHandler = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_mockHttpHandler.Object)
        {
            BaseAddress = new Uri("https://api.open-meteo.com/")
        };
        _service = new OpenMeteoElevationProfileService(_httpClient);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithNullHttpClient_ThrowsArgumentNullException()
    {
        // Act & Assert
        Action act = () => new OpenMeteoElevationProfileService(null!);
        act.Should().Throw<ArgumentNullException>().WithParameterName("httpClient");
    }

    [Fact]
    public void MaximumPointsPerRequest_Returns100()
    {
        // Assert
        _service.MaximumPointsPerRequest.Should().Be(100);
    }

    #endregion

    #region GetElevationsAsync - Argument Validation Tests

    [Fact]
    public async Task GetElevationsAsync_NullCoordinates_ThrowsArgumentNullException()
    {
        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync(null!, CancellationToken.None))
            .Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("coordinates");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetElevationsAsync_InvalidCoordinateCount_ThrowsArgumentOutOfRangeException(int count)
    {
        // Arrange
        var coordinates = _fixture.CreateMany<GeoCoordinate>(count).ToArray();

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync(coordinates, CancellationToken.None))
            .Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithParameterName("coordinates");
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_InvalidLatitude_ThrowsArgumentOutOfRangeException(
        GeoCoordinate validCoordinate)
    {
        // Arrange
        var invalidCoordinates = new[]
        {
            new GeoCoordinate(91, 0),   // Latitude > 90
            new GeoCoordinate(-91, 0),  // Latitude < -90
            new GeoCoordinate(double.NaN, 0),
            new GeoCoordinate(double.PositiveInfinity, 0),
            new GeoCoordinate(double.NegativeInfinity, 0),
        };

        foreach (var coord in invalidCoordinates)
        {
            var coordinates = new[] { coord };

            // Act & Assert
            await _service.Invoking(s => s.GetElevationsAsync(coordinates, CancellationToken.None))
                .Should().ThrowAsync<ArgumentOutOfRangeException>()
                .WithParameterName("coordinates");
        }
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_InvalidLongitude_ThrowsArgumentOutOfRangeException(
        GeoCoordinate validCoordinate)
    {
        // Arrange
        var invalidCoordinates = new[]
        {
            new GeoCoordinate(0, 181),   // Longitude > 180
            new GeoCoordinate(0, -181),  // Longitude < -180
            new GeoCoordinate(0, double.NaN),
            new GeoCoordinate(0, double.PositiveInfinity),
            new GeoCoordinate(0, double.NegativeInfinity),
        };

        foreach (var coord in invalidCoordinates)
        {
            var coordinates = new[] { coord };

            // Act & Assert
            await _service.Invoking(s => s.GetElevationsAsync(coordinates, CancellationToken.None))
                .Should().ThrowAsync<ArgumentOutOfRangeException>()
                .WithParameterName("coordinates");
        }
    }

    #endregion

    #region GetElevationsAsync - Success Tests

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_ValidSingleCoordinate_ReturnsElevation(
        GeoCoordinate coordinate,
        double elevation)
    {
        // Arrange
        var responseJson = CreateElevationResponseJson([elevation]);
        SetupHttpResponse(HttpStatusCode.OK, responseJson);

        // Act
        var result = await _service.GetElevationsAsync([coordinate], CancellationToken.None);

        // Assert
        result.Should().HaveCount(1);
        result[0].Should().Be(elevation);
        VerifyRequestWasMade(coordinate);
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_ValidMultipleCoordinates_ReturnsElevations(
        GeoCoordinate[] coordinates,
        double[] elevations)
    {
        // Arrange
        var responseJson = CreateElevationResponseJson(elevations);
        SetupHttpResponse(HttpStatusCode.OK, responseJson);

        // Act
        var result = await _service.GetElevationsAsync(coordinates, CancellationToken.None);

        // Assert
        result.Should().HaveCount(elevations.Length);
        result.Should().BeEquivalentTo(elevations);
        VerifyRequestWasMade(coordinates);
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_CancellationToken_PropagatesToHttpClient(
        GeoCoordinate coordinate,
        double elevation)
    {
        // Arrange
        var cts = new CancellationTokenSource();
        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (_, cancellationToken) =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.OK);
            });

        // Act
        var task = _service.GetElevationsAsync([coordinate], cts.Token);
        cts.Cancel();

        // Assert
        await task.Invoking(t => t).Should().ThrowAsync<OperationCanceledException>();
    }

    #endregion

    #region GetElevationsAsync - HTTP Error Tests

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_Http404_ThrowsHttpRequestException(
        GeoCoordinate coordinate)
    {
        // Arrange
        SetupHttpResponse(HttpStatusCode.NotFound, "Not Found");

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync([coordinate], CancellationToken.None))
            .Should().ThrowAsync<HttpRequestException>()
            .Where(e => e.StatusCode == HttpStatusCode.NotFound);
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_Http500_ThrowsHttpRequestException(
        GeoCoordinate coordinate)
    {
        // Arrange
        SetupHttpResponse(HttpStatusCode.InternalServerError, "Server Error");

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync([coordinate], CancellationToken.None))
            .Should().ThrowAsync<HttpRequestException>()
            .Where(e => e.StatusCode == HttpStatusCode.InternalServerError);
    }

    #endregion

    #region GetElevationsAsync - Response Validation Tests

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_NullElevationArray_ThrowsInvalidDataException(
        GeoCoordinate coordinate)
    {
        // Arrange
        var responseJson = """{"elevation": null}""";
        SetupHttpResponse(HttpStatusCode.OK, responseJson);

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync([coordinate], CancellationToken.None))
            .Should().ThrowAsync<InvalidDataException>()
            .WithMessage("Open-Meteo returned an incomplete or invalid elevation profile.");
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_MissingElevationProperty_ThrowsInvalidDataException(
        GeoCoordinate coordinate)
    {
        // Arrange
        var responseJson = """{}""";
        SetupHttpResponse(HttpStatusCode.OK, responseJson);

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync([coordinate], CancellationToken.None))
            .Should().ThrowAsync<InvalidDataException>();
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_ElevationCountMismatch_ThrowsInvalidDataException(
        GeoCoordinate[] coordinates)
    {
        // Arrange - return fewer elevations than coordinates
        var elevations = new double[coordinates.Length - 1];
        var responseJson = CreateElevationResponseJson(elevations);
        SetupHttpResponse(HttpStatusCode.OK, responseJson);

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync(coordinates, CancellationToken.None))
            .Should().ThrowAsync<InvalidDataException>()
            .WithMessage("Open-Meteo returned an incomplete or invalid elevation profile.");
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_NullElevationInArray_ThrowsInvalidDataException(
        GeoCoordinate coordinate)
    {
        // Arrange
        var responseJson = """{"elevation": [100, null, 200]}""";
        SetupHttpResponse(HttpStatusCode.OK, responseJson);

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync([coordinate, _fixture.Create<GeoCoordinate>(), _fixture.Create<GeoCoordinate>()], CancellationToken.None))
            .Should().ThrowAsync<InvalidDataException>();
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_NonFiniteElevation_ThrowsInvalidDataException(
        GeoCoordinate coordinate)
    {
        // Arrange
        var responseJson = """{"elevation": [100, NaN, 200]}""";
        SetupHttpResponse(HttpStatusCode.OK, responseJson);

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync([coordinate, _fixture.Create<GeoCoordinate>(), _fixture.Create<GeoCoordinate>()], CancellationToken.None))
            .Should().ThrowAsync<InvalidDataException>();
    }

    [Theory]
    [AutoMoqData]
    public async Task GetElevationsAsync_InvalidJson_ThrowsJsonException(
        GeoCoordinate coordinate)
    {
        // Arrange
        SetupHttpResponse(HttpStatusCode.OK, "invalid json");

        // Act & Assert
        await _service.Invoking(s => s.GetElevationsAsync([coordinate], CancellationToken.None))
            .Should().ThrowAsync<JsonException>();
    }

    #endregion

    #region Helper Methods

    private void SetupHttpResponse(HttpStatusCode statusCode, string content)
    {
        var response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content)
        };

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);
    }

    private string CreateElevationResponseJson(double[] elevations)
    {
        var elevationArray = string.Join(",", elevations.Select(e => e.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
        return $"{{\"elevation\": [{elevationArray}]}}";
    }

    private void VerifyRequestWasMade(params GeoCoordinate[] expectedCoordinates)
    {
        _mockHttpHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Get &&
                req.RequestUri!.ToString().Contains("v1/elevation") &&
                req.RequestUri.ToString().Contains("latitude=") &&
                req.RequestUri.ToString().Contains("longitude=")),
            ItExpr.IsAny<CancellationToken>());
    }

    #endregion
}