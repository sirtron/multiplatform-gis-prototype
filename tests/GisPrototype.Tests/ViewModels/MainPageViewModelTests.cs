using System;
using System.Collections.Generic;
using System.Threading;
using AutoFixture;
using FluentAssertions;
using GisPrototype.Models;
using GisPrototype.Services;
using GisPrototype.ViewModels;
using Moq;
using Xunit;

namespace GisPrototype.Tests.ViewModels;

/// <summary>
/// Unit tests for <see cref="MainPageViewModel"/>.
/// Follows Microsoft unit testing guidelines:
/// - Test class named after the class under test with "Tests" suffix
/// - Test methods named using "MethodName_Scenario_ExpectedBehavior" pattern
/// - Uses AutoFixture with AutoMoq for test data generation
/// - Uses FluentAssertions for readable assertions
/// </summary>
public class MainPageViewModelTests
{
    private readonly Mock<IElevationProfileService> _mockElevationService;
    private readonly MainPageViewModel _viewModel;
    private readonly IFixture _fixture;

    public MainPageViewModelTests()
    {
        _fixture = new Fixture().Customize(new global::AutoFixture.AutoMoq.AutoMoqCustomization());
        _fixture.Register<GeoCoordinate>(() => new GeoCoordinate(
            _fixture.Create<double>() % 181 - 90,
            _fixture.Create<double>() % 361 - 180));
        _mockElevationService = new Mock<IElevationProfileService>();
        _mockElevationService.SetupGet(s => s.MaximumPointsPerRequest).Returns(100);
        _viewModel = new MainPageViewModel(_mockElevationService.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithNullService_ThrowsArgumentNullException()
    {
        // Act & Assert
        Action act = () => new MainPageViewModel(null!);
        act.Should().Throw<ArgumentNullException>().WithParameterName("elevationProfileService");
    }

    [Fact]
    public void Constructor_InitializesDefaultValues()
    {
        // Assert
        _viewModel.StatusMessage.Should().Be("Cargando estilo local...");
        _viewModel.ProfileToolText.Should().Be("Dibujar perfil");
        _viewModel.IsProfilePanelVisible.Should().BeFalse();
        _viewModel.ProfileDistanceText.Should().Be("Distancia: -");
        _viewModel.ProfileStartText.Should().BeEmpty();
        _viewModel.ProfileEndText.Should().BeEmpty();
        _viewModel.ProfileLine.Should().BeEmpty();
        _viewModel.ElevationSamples.Should().BeEmpty();
        _viewModel.ElevationStatus.Should().Be("Esperando una linea para consultar la elevacion.");
        _viewModel.IsProfileLoading.Should().BeFalse();
        _viewModel.IsProfileSelectionActive.Should().BeFalse();
        _viewModel.ProfilePreviewStart.Should().BeNull();
    }

    #endregion

    #region ToggleProfileSelection Tests

    [Fact]
    public void ToggleProfileSelection_WhenNotSelecting_EntersSelectionMode()
    {
        // Act
        _viewModel.ToggleProfileSelectionCommand.Execute(null);

        // Assert
        _viewModel.IsProfilePanelVisible.Should().BeFalse();
        _viewModel.ProfileToolText.Should().Be("Cancelar perfil");
        _viewModel.StatusMessage.Should().Be("Haz clic en los puntos inicial y final del mapa.");
        _viewModel.ProfileLine.Should().BeEmpty();
        _viewModel.ElevationSamples.Should().BeEmpty();
        _viewModel.ElevationStatus.Should().Be("Esperando una linea para consultar la elevacion.");
    }

    [Fact]
    public void ToggleProfileSelection_WhenSelecting_CancelsSelection()
    {
        // Arrange
        _viewModel.ToggleProfileSelectionCommand.Execute(null); // Enter selection mode

        // Act
        _viewModel.ToggleProfileSelectionCommand.Execute(null); // Cancel selection

        // Assert
        _viewModel.ProfileToolText.Should().Be("Dibujar perfil");
        _viewModel.StatusMessage.Should().Be("Dibujo del perfil cancelado.");
        _viewModel.IsProfileSelectionActive.Should().BeFalse();
        _viewModel.ProfilePreviewStart.Should().BeNull();
    }

    #endregion

    #region MapClicked Tests

    [Fact]
    public void MapClicked_WhenNotSelecting_DoesNothing()
    {
        // Arrange
        var coordinate = _fixture.Create<GeoCoordinate>();

        // Act
        _viewModel.MapClickedCommand.Execute(coordinate);

        // Assert
        _viewModel.ProfileLine.Should().BeEmpty();
        _viewModel.IsProfilePanelVisible.Should().BeFalse();
        _mockElevationService.Verify(
            s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void MapClicked_FirstClick_SetsStartPoint()
    {
        // Arrange
        var coordinate = _fixture.Create<GeoCoordinate>();
        _viewModel.ToggleProfileSelectionCommand.Execute(null);

        // Act
        _viewModel.MapClickedCommand.Execute(coordinate);

        // Assert
        _viewModel.StatusMessage.Should().Be("Punto inicial seleccionado. Haz clic en el punto final.");
        _viewModel.ProfileLine.Should().BeEmpty();
        _viewModel.IsProfilePanelVisible.Should().BeFalse();
        _viewModel.IsProfileSelectionActive.Should().BeTrue();
        _viewModel.ProfilePreviewStart.Should().Be(coordinate);
    }

    [Theory]
    [AutoMoqData]
    public void MapClicked_SecondClick_CreatesProfileAndRequestsElevation(
        GeoCoordinate start,
        GeoCoordinate end,
        double distanceMeters,
        IReadOnlyList<double> elevations)
    {
        // Arrange
        _viewModel.ToggleProfileSelectionCommand.Execute(null);
        _viewModel.MapClickedCommand.Execute(start);

        _mockElevationService
            .Setup(s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(elevations);

        // Act
        _viewModel.MapClickedCommand.Execute(end);

        // Assert
        _viewModel.ProfileLine.Should().HaveCount(2);
        _viewModel.ProfileLine.Should().ContainInOrder(start, end);
        _viewModel.IsProfilePanelVisible.Should().BeTrue();
        _viewModel.ProfileToolText.Should().Be("Dibujar perfil");
        _viewModel.ProfileDistanceText.Should().NotBe("Distancia: -");
        _viewModel.ProfileStartText.Should().Contain("Inicio:");
        _viewModel.ProfileEndText.Should().Contain("Fin:");
        _viewModel.IsProfileSelectionActive.Should().BeFalse();
        _viewModel.ProfilePreviewStart.Should().BeNull();

        _mockElevationService.Verify(
            s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region CloseProfile Tests

    [Fact]
    public void CloseProfile_ClearsProfileAndResetsState()
    {
        // Arrange
        var coordinate = _fixture.Create<GeoCoordinate>();
        _viewModel.ToggleProfileSelectionCommand.Execute(null);
        _viewModel.MapClickedCommand.Execute(coordinate);
        _viewModel.MapClickedCommand.Execute(_fixture.Create<GeoCoordinate>());

        // Act
        _viewModel.CloseProfileCommand.Execute(null);

        // Assert
        _viewModel.IsProfilePanelVisible.Should().BeFalse();
        _viewModel.ProfileLine.Should().BeEmpty();
        _viewModel.ElevationSamples.Should().BeEmpty();
        _viewModel.StatusMessage.Should().Be("Perfil cerrado.");
    }

    #endregion

    #region SetStatus Tests

    [Theory]
    [AutoMoqData]
    public void SetStatus_UpdatesStatusMessage(string message)
    {
        // Act
        _viewModel.SetStatus(message);

        // Assert
        _viewModel.StatusMessage.Should().Be(message);
    }

    #endregion

    #region CalculateDistanceMeters Tests

    [Theory]
    [InlineAutoMoqData(0, 0, 0, 0, 0)] // Same point
    [InlineAutoMoqData(0, 0, 0, 1, 111319.5)] // ~1 degree longitude at equator
    [InlineAutoMoqData(0, 0, 1, 0, 110574.0)] // ~1 degree latitude
    public void CalculateDistanceMeters_KnownCoordinates_ReturnsExpectedDistance(
        double lat1, double lon1, double lat2, double lon2, double expectedMeters)
    {
        // Arrange
        var start = new GeoCoordinate(lat1, lon1);
        var end = new GeoCoordinate(lat2, lon2);

        // Act - using reflection to test private method
        var method = typeof(MainPageViewModel).GetMethod(
            "CalculateDistanceMeters",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var result = (double)method!.Invoke(null, [start, end])!;

        // Assert
        result.Should().BeApproximately(expectedMeters, expectedMeters * 0.01); // Within 1%
    }

    #endregion

    #region CreateProfileCoordinates Tests

    [Fact]
    public void CreateProfileCoordinates_SameStartAndEnd_ReturnsSingleCoordinate()
    {
        // Arrange
        var coordinate = _fixture.Create<GeoCoordinate>();

        // Act
        var method = typeof(MainPageViewModel).GetMethod(
            "CreateProfileCoordinates",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var result = (List<GeoCoordinate>)method!.Invoke(_viewModel, [coordinate, coordinate, 0])!;

        // Assert
        result.Should().HaveCount(1);
        result[0].Should().Be(coordinate);
    }

    [Theory]
    [AutoMoqData]
    public void CreateProfileCoordinates_ValidDistance_ReturnsCorrectSampleCount(
        GeoCoordinate start,
        GeoCoordinate end)
    {
        // Arrange
        var distance = 1000.0; // 1 km
        var expectedSamples = Math.Clamp((int)Math.Ceiling(distance / 90.0) + 1, 2, 100);

        // Act
        var method = typeof(MainPageViewModel).GetMethod(
            "CreateProfileCoordinates",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var result = (List<GeoCoordinate>)method!.Invoke(_viewModel, [start, end, distance])!;

        // Assert
        result.Should().HaveCount(expectedSamples);
        result.First().Should().Be(start);
        result.Last().Should().Be(end);
    }

    #endregion

    #region NormalizeLongitude Tests

    [Theory]
    [InlineAutoMoqData(0, 0)]
    [InlineAutoMoqData(180, -180)]
    [InlineAutoMoqData(-180, -180)]
    [InlineAutoMoqData(360, 0)]
    [InlineAutoMoqData(-360, 0)]
    [InlineAutoMoqData(540, -180)]
    [InlineAutoMoqData(-540, -180)]
    [InlineAutoMoqData(45, 45)]
    [InlineAutoMoqData(-45, -45)]
    [InlineAutoMoqData(190, -170)]
    [InlineAutoMoqData(-190, 170)]
    public void NormalizeLongitude_VariousInputs_ReturnsNormalizedValue(
        double input, double expected)
    {
        // Act
        var method = typeof(MainPageViewModel).GetMethod(
            "NormalizeLongitude",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var result = (double)method!.Invoke(null, [input])!;

        // Assert
        result.Should().BeApproximately(expected, 0.0001);
    }

    #endregion

    #region FormatCoordinate Tests

    [Theory]
    [InlineAutoMoqData(0, 0, "0.00000, 0.00000")]
    [InlineAutoMoqData(45.123456, -120.654321, "45.12346, -120.65432")]
    [InlineAutoMoqData(-90, 180, "-90.00000, 180.00000")]
    public void FormatCoordinate_VariousInputs_ReturnsFormattedString(
        double lat, double lon, string expected)
    {
        // Arrange
        var coordinate = new GeoCoordinate(lat, lon);

        // Act
        var method = typeof(MainPageViewModel).GetMethod(
            "FormatCoordinate",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var result = (string)method!.Invoke(null, [coordinate])!;

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region FormatDistance Tests

    [Theory]
    [InlineAutoMoqData(0, "0 m")]
    [InlineAutoMoqData(500, "500 m")]
    [InlineAutoMoqData(999, "999 m")]
    [InlineAutoMoqData(1000, "1.00 km")]
    [InlineAutoMoqData(1500, "1.50 km")]
    [InlineAutoMoqData(10000, "10.00 km")]
    public void FormatDistance_VariousInputs_ReturnsFormattedString(
        double distanceMeters, string expected)
    {
        // Act
        var method = typeof(MainPageViewModel).GetMethod(
            "FormatDistance",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var result = (string)method!.Invoke(null, [distanceMeters])!;

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region LoadElevationProfileAsync Tests

    [Fact]
    public async Task LoadElevationProfileAsync_ServiceThrowsHttpRequestException_UpdatesErrorStatus()
    {
        // Arrange
        var start = _fixture.Create<GeoCoordinate>();
        var end = _fixture.Create<GeoCoordinate>();

        _mockElevationService
            .Setup(s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Network error"));

        _viewModel.ToggleProfileSelectionCommand.Execute(null);
        _viewModel.MapClickedCommand.Execute(start);

        // Act
        _viewModel.MapClickedCommand.Execute(end);

        // Wait for async operation
        await Task.Delay(100);

        // Assert
        _viewModel.ElevationStatus.Should().Contain("No se pudo cargar la elevacion");
        _viewModel.StatusMessage.Should().Be("Error al consultar el proveedor de elevacion.");
        _viewModel.IsProfileLoading.Should().BeFalse();
    }

    [Fact]
    public async Task LoadElevationProfileAsync_ServiceThrowsJsonException_UpdatesErrorStatus()
    {
        // Arrange
        var start = _fixture.Create<GeoCoordinate>();
        var end = _fixture.Create<GeoCoordinate>();

        _mockElevationService
            .Setup(s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new System.Text.Json.JsonException("Invalid JSON"));

        _viewModel.ToggleProfileSelectionCommand.Execute(null);
        _viewModel.MapClickedCommand.Execute(start);

        // Act
        _viewModel.MapClickedCommand.Execute(end);

        // Wait for async operation
        await Task.Delay(100);

        // Assert
        _viewModel.ElevationStatus.Should().Contain("No se pudo cargar la elevacion");
        _viewModel.IsProfileLoading.Should().BeFalse();
    }

    [Fact]
    public async Task LoadElevationProfileAsync_Cancellation_DoesNotUpdateState()
    {
        // Arrange
        var start = _fixture.Create<GeoCoordinate>();
        var end = _fixture.Create<GeoCoordinate>();

        var tcs = new TaskCompletionSource<IReadOnlyList<double>>();
        _mockElevationService
            .Setup(s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()))
            .Returns(tcs.Task);

        _viewModel.ToggleProfileSelectionCommand.Execute(null);
        _viewModel.MapClickedCommand.Execute(start);
        _viewModel.MapClickedCommand.Execute(end); // This starts the load

        // Act - trigger another request which cancels the first
        _viewModel.ToggleProfileSelectionCommand.Execute(null);
        _viewModel.MapClickedCommand.Execute(start);
        _viewModel.MapClickedCommand.Execute(_fixture.Create<GeoCoordinate>());

        tcs.SetResult(_fixture.CreateMany<double>(5).ToArray());

        // Wait for async operations
        await Task.Delay(100);

        // Assert - first request should have been cancelled, second should be active or complete
        _viewModel.IsProfileLoading.Should().BeFalse(); // Second request should complete or be cancelled
    }

    [Fact]
    public async Task LoadElevationProfileAsync_MismatchedElevationCount_ThrowsInvalidDataException()
    {
        // Arrange
        var start = _fixture.Create<GeoCoordinate>();
        var end = _fixture.Create<GeoCoordinate>();

        // Return fewer elevations than requested coordinates
        _mockElevationService
            .Setup(s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([100.0, 200.0]); // Only 2 elevations

        _viewModel.ToggleProfileSelectionCommand.Execute(null);
        _viewModel.MapClickedCommand.Execute(start);

        // Act
        _viewModel.MapClickedCommand.Execute(end);

        // Wait for async operation
        await Task.Delay(100);

        // Assert
        _viewModel.ElevationStatus.Should().Contain("No se pudo cargar la elevacion");
        _viewModel.IsProfileLoading.Should().BeFalse();
    }

    #endregion
}