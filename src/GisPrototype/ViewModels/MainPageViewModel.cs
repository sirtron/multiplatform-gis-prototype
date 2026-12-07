using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GisPrototype.Models;
using GisPrototype.Services;

namespace GisPrototype.ViewModels;

public partial class MainPageViewModel : ObservableObject
{
    private const double ElevationResolutionMeters = 90;

    private readonly IElevationProfileService _elevationProfileService;
    private CancellationTokenSource? _elevationRequestCancellation;
    private int _elevationRequestVersion;

    public MainPageViewModel(IElevationProfileService elevationProfileService)
    {
        _elevationProfileService = elevationProfileService
            ?? throw new ArgumentNullException(nameof(elevationProfileService));
    }

    [ObservableProperty]
    private string _statusMessage = "Cargando estilo local...";

    [ObservableProperty]
    private string _profileToolText = "Dibujar perfil";

    [ObservableProperty]
    private bool _isProfilePanelVisible;

    [ObservableProperty]
    private string _profileDistanceText = "Distancia: -";

    [ObservableProperty]
    private string _profileStartText = string.Empty;

    [ObservableProperty]
    private string _profileEndText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<GeoCoordinate> _profileLine = Array.Empty<GeoCoordinate>();

    [ObservableProperty]
    private IReadOnlyList<ElevationSample> _elevationSamples = Array.Empty<ElevationSample>();

    [ObservableProperty]
    private string _elevationStatus = "Esperando una linea para consultar la elevacion.";

    [ObservableProperty]
    private bool _isProfileLoading;

    [ObservableProperty]
    private bool _isProfileSelectionActive;

    [ObservableProperty]
    private GeoCoordinate? _profilePreviewStart;

    [RelayCommand]
    private void ToggleProfileSelection()
    {
        if (IsProfileSelectionActive)
        {
            IsProfileSelectionActive = false;
            ProfilePreviewStart = null;
            ProfileToolText = "Dibujar perfil";
            StatusMessage = "Dibujo del perfil cancelado.";
            return;
        }

        CancelElevationRequest();
        ProfilePreviewStart = null;
        IsProfileSelectionActive = true;
        IsProfilePanelVisible = false;
        ProfileLine = Array.Empty<GeoCoordinate>();
        ElevationSamples = Array.Empty<ElevationSample>();
        ElevationStatus = "Esperando una linea para consultar la elevacion.";
        ProfileToolText = "Cancelar perfil";
        StatusMessage = "Haz clic en los puntos inicial y final del mapa.";
    }

    [RelayCommand]
    private async Task MapClicked(GeoCoordinate coordinate)
    {
        if (!IsProfileSelectionActive)
            return;

        if (ProfilePreviewStart is not { } start)
        {
            ProfilePreviewStart = coordinate;
            StatusMessage = "Punto inicial seleccionado. Haz clic en el punto final.";
            return;
        }

        IsProfileSelectionActive = false;
        ProfilePreviewStart = null;
        ProfileToolText = "Dibujar perfil";
        ProfileLine = new[] { start, coordinate };
        var distanceMeters = CalculateDistanceMeters(start, coordinate);
        ProfileDistanceText = $"Distancia: {FormatDistance(distanceMeters)}";
        ProfileStartText = $"Inicio: {FormatCoordinate(start)}";
        ProfileEndText = $"Fin: {FormatCoordinate(coordinate)}";
        IsProfilePanelVisible = true;
        await LoadElevationProfileAsync(start, coordinate, distanceMeters);
    }

    [RelayCommand]
    private void CloseProfile()
    {
        CancelElevationRequest();
        IsProfilePanelVisible = false;
        IsProfileSelectionActive = false;
        ProfilePreviewStart = null;
        ProfileLine = Array.Empty<GeoCoordinate>();
        ElevationSamples = Array.Empty<ElevationSample>();
        StatusMessage = "Perfil cerrado.";
    }

    public void SetStatus(string message) => StatusMessage = message;

    private static double CalculateDistanceMeters(GeoCoordinate start, GeoCoordinate end)
    {
        const double earthRadiusMeters = 6_371_008.8;
        var startLatitude = DegreesToRadians(start.Latitude);
        var endLatitude = DegreesToRadians(end.Latitude);
        var latitudeDelta = endLatitude - startLatitude;
        var longitudeDelta = DegreesToRadians(NormalizeLongitude(end.Longitude - start.Longitude));

        var haversine = Math.Pow(Math.Sin(latitudeDelta / 2), 2)
            + Math.Cos(startLatitude) * Math.Cos(endLatitude)
            * Math.Pow(Math.Sin(longitudeDelta / 2), 2);
        return earthRadiusMeters * 2 * Math.Asin(Math.Min(1, Math.Sqrt(haversine)));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;

    private async Task LoadElevationProfileAsync(
        GeoCoordinate start,
        GeoCoordinate end,
        double distanceMeters)
    {
        CancelElevationRequest();

        var requestCancellation = new CancellationTokenSource();
        _elevationRequestCancellation = requestCancellation;
        var requestVersion = _elevationRequestVersion;
        var coordinates = CreateProfileCoordinates(start, end, distanceMeters);
        IsProfileLoading = true;
        ElevationStatus = "Consultando elevacion en Open-Meteo...";
        StatusMessage = "Linea dibujada; consultando el perfil de elevacion.";

        try
        {
            var elevations = await _elevationProfileService.GetElevationsAsync(
                coordinates,
                requestCancellation.Token);

            if (requestVersion != _elevationRequestVersion)
                return;

            if (elevations is null || elevations.Count != coordinates.Count)
                throw new InvalidDataException("El proveedor devolvio una cantidad inesperada de elevaciones.");

            ElevationSamples = elevations
                .Select((elevation, index) => new ElevationSample(
                    coordinates.Count == 1
                        ? 0
                        : distanceMeters * index / (coordinates.Count - 1),
                    elevation))
                .ToArray();
            ElevationStatus = "Perfil cargado desde Copernicus DEM GLO-90.";
            StatusMessage = "Perfil de elevacion cargado.";
        }
        catch (OperationCanceledException) when (requestCancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (
            exception is HttpRequestException
                or JsonException
                or InvalidDataException
                or IOException
                or TaskCanceledException)
        {
            if (requestVersion == _elevationRequestVersion)
            {
                ElevationStatus = $"No se pudo cargar la elevacion: {exception.Message}";
                StatusMessage = "Error al consultar el proveedor de elevacion.";
            }
        }
        finally
        {
            requestCancellation.Dispose();
            if (requestVersion == _elevationRequestVersion)
            {
                _elevationRequestCancellation = null;
                IsProfileLoading = false;
            }
        }
    }

    private List<GeoCoordinate> CreateProfileCoordinates(
        GeoCoordinate start,
        GeoCoordinate end,
        double distanceMeters)
    {
        var sampleCount = distanceMeters < 1
            ? 1
            : Math.Clamp(
                (int)Math.Ceiling(distanceMeters / ElevationResolutionMeters) + 1,
                2,
                _elevationProfileService.MaximumPointsPerRequest);
        var longitudeDelta = NormalizeLongitude(end.Longitude - start.Longitude);
        var coordinates = new List<GeoCoordinate>(sampleCount);

        for (var index = 0; index < sampleCount; index++)
        {
            var fraction = sampleCount == 1 ? 0 : index / (double)(sampleCount - 1);
            coordinates.Add(new GeoCoordinate(
                start.Latitude + (end.Latitude - start.Latitude) * fraction,
                NormalizeLongitude(start.Longitude + longitudeDelta * fraction)));
        }

        return coordinates;
    }

    private void CancelElevationRequest()
    {
        _elevationRequestVersion++;
        _elevationRequestCancellation?.Cancel();
        _elevationRequestCancellation = null;
        IsProfileLoading = false;
    }

    private static double NormalizeLongitude(double longitude)
    {
        if (!double.IsFinite(longitude))
            throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be finite.");

        var normalized = longitude % 360;
        if (normalized >= 180)
            normalized -= 360;
        else if (normalized < -180)
            normalized += 360;

        return normalized;
    }

    private static string FormatCoordinate(GeoCoordinate coordinate)
        => string.Format(
            CultureInfo.InvariantCulture,
            "{0:F5}, {1:F5}",
            coordinate.Latitude,
            coordinate.Longitude);

    private static string FormatDistance(double distanceMeters)
        => distanceMeters >= 1000
            ? string.Format(CultureInfo.InvariantCulture, "{0:F2} km", distanceMeters / 1000)
            : string.Format(CultureInfo.InvariantCulture, "{0:F0} m", distanceMeters);
}
