using System.Globalization;
using System.Text.Json;
using GeoJSON.Text.Feature;
using MapLibreNative.Maui.Handlers.Geometry;

namespace GisPrototype;

public partial class MainPage : ContentPage
{
    private LatLng? _profileStart;
    private bool _isSelectingProfile;

    public MainPage()
    {
        InitializeComponent();
        Map.MapClickCommand = new Command<LatLng>(OnMapClicked);
    }

    private void OnProfileToolClicked(object? sender, EventArgs e)
    {
        if (_isSelectingProfile)
        {
            CancelProfileSelection();
            return;
        }

        _profileStart = null;
        _isSelectingProfile = true;
        ProfilePanel.IsVisible = false;
        if (Map.IsStyleLoaded)
            Map.SetGeoJsonSource("profile-line", CreateEmptyFeatureCollection());
        ProfileToolButton.Text = "Cancelar perfil";
        StatusLabel.Text = "Haz clic en los puntos inicial y final del mapa.";
    }

    private void OnMapClicked(LatLng coordinate)
    {
        if (!_isSelectingProfile)
            return;

        if (_profileStart is null)
        {
            _profileStart = coordinate;
            StatusLabel.Text = "Punto inicial seleccionado. Haz clic en el punto final.";
            return;
        }

        var start = _profileStart;
        _isSelectingProfile = false;
        ProfileToolButton.Text = "Dibujar perfil";

        Map.SetGeoJsonSource("profile-line", CreateProfileFeatureCollection(start, coordinate));

        var distanceMeters = CalculateDistanceMeters(start, coordinate);
        ProfileDistanceLabel.Text = $"Distancia: {FormatDistance(distanceMeters)}";
        ProfileStartLabel.Text = $"Inicio: {FormatCoordinate(start)}";
        ProfileEndLabel.Text = $"Fin: {FormatCoordinate(coordinate)}";
        ProfilePanel.IsVisible = true;
        StatusLabel.Text = "Linea del perfil dibujada.";
    }

    private void OnCloseProfileClicked(object? sender, EventArgs e)
    {
        ProfilePanel.IsVisible = false;
        _profileStart = null;
        Map.SetGeoJsonSource("profile-line", CreateEmptyFeatureCollection());
        StatusLabel.Text = "Perfil cerrado.";
    }

    private void CancelProfileSelection()
    {
        _isSelectingProfile = false;
        _profileStart = null;
        ProfileToolButton.Text = "Dibujar perfil";
        StatusLabel.Text = "Dibujo del perfil cancelado.";
    }

    private static FeatureCollection CreateProfileFeatureCollection(LatLng start, LatLng end)
    {
        var json = $$"""
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "properties": {},
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [
                      [{{start.Longitude.ToString(CultureInfo.InvariantCulture)}}, {{start.Latitude.ToString(CultureInfo.InvariantCulture)}}],
                      [{{end.Longitude.ToString(CultureInfo.InvariantCulture)}}, {{end.Latitude.ToString(CultureInfo.InvariantCulture)}}]
                    ]
                  }
                }
              ]
            }
            """;

        return JsonSerializer.Deserialize<FeatureCollection>(json)
            ?? throw new JsonException("Could not create the profile line GeoJSON.");
    }

    private static FeatureCollection CreateEmptyFeatureCollection()
        => JsonSerializer.Deserialize<FeatureCollection>(
            """{"type":"FeatureCollection","features":[]}""")
            ?? throw new JsonException("Could not create an empty profile GeoJSON collection.");

    private static double CalculateDistanceMeters(LatLng start, LatLng end)
    {
        const double earthRadiusMeters = 6_371_008.8;
        var startLatitude = DegreesToRadians(start.Latitude);
        var endLatitude = DegreesToRadians(end.Latitude);
        var latitudeDelta = endLatitude - startLatitude;
        var longitudeDelta = DegreesToRadians(end.Longitude - start.Longitude);

        var haversine = Math.Pow(Math.Sin(latitudeDelta / 2), 2)
            + Math.Cos(startLatitude) * Math.Cos(endLatitude)
            * Math.Pow(Math.Sin(longitudeDelta / 2), 2);
        return earthRadiusMeters * 2 * Math.Asin(Math.Min(1, Math.Sqrt(haversine)));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;

    private static string FormatCoordinate(LatLng coordinate)
        => string.Format(
            CultureInfo.InvariantCulture,
            "{0:F5}, {1:F5}",
            coordinate.Latitude,
            coordinate.Longitude);

    private static string FormatDistance(double distanceMeters)
        => distanceMeters >= 1000
            ? string.Format(CultureInfo.InvariantCulture, "{0:F2} km", distanceMeters / 1000)
            : string.Format(CultureInfo.InvariantCulture, "{0:F0} m", distanceMeters);

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            // Estilo 100 % local: sin servidores de teselas ni red.
            using var stream = await FileSystem.OpenAppPackageFileAsync("offline-style.json");
            using var reader = new StreamReader(stream);
            Map.StyleUrl = await reader.ReadToEndAsync();   // acepta JSON inline
            StatusLabel.Text = "Estilo local cargado (offline)";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Error: {ex.Message}";
        }
    }
}
