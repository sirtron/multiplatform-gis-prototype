using System.ComponentModel;
using System.Text.Json;
using GeoJSON.Text.Feature;
using GisPrototype.Models;
using GisPrototype.ViewModels;
using GisPrototype.Views;
using MapLibreNative.Maui.Handlers.Geometry;

namespace GisPrototype;

public partial class MainPage : ContentPage
{
    private readonly MainPageViewModel _viewModel;
    private readonly ElevationProfileDrawable _elevationProfileDrawable = new();

    public MainPage(MainPageViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        ElevationChart.Drawable = _elevationProfileDrawable;
        _elevationProfileDrawable.SetSamples(_viewModel.ElevationSamples);

        Map.MapClickCommand = new Command<LatLng>(coordinate =>
            _viewModel.MapClickedCommand.Execute(
                new GeoCoordinate(coordinate.Latitude, coordinate.Longitude)));
        Map.StyleLoaded += (_, _) => UpdateProfileLine();
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainPageViewModel.ProfileLine))
            UpdateProfileLine();
        else if (e.PropertyName == nameof(MainPageViewModel.ElevationSamples))
        {
            _elevationProfileDrawable.SetSamples(_viewModel.ElevationSamples);
            ElevationChart.Invalidate();
        }
    }

    private void UpdateProfileLine()
    {
        if (!Map.IsStyleLoaded)
            return;

        var featureCollection = CreateProfileFeatureCollection(_viewModel.ProfileLine);
        Map.SetGeoJsonSource("profile-line", featureCollection);
    }

    private static FeatureCollection CreateProfileFeatureCollection(
        IReadOnlyList<GeoCoordinate> profileLine)
    {
        object[] features = profileLine.Count == 2
            ? new object[]
            {
                new
                {
                    type = "Feature",
                    properties = new Dictionary<string, object>(),
                    geometry = new
                    {
                        type = "LineString",
                        coordinates = profileLine
                            .Select(point => new[] { point.Longitude, point.Latitude })
                            .ToArray()
                    }
                }
            }
            : Array.Empty<object>();

        var json = JsonSerializer.Serialize(new
        {
            type = "FeatureCollection",
            features
        });

        return JsonSerializer.Deserialize<FeatureCollection>(json)
            ?? throw new JsonException("Could not create the profile line GeoJSON.");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("offline-style.json");
            using var reader = new StreamReader(stream);
            Map.StyleUrl = await reader.ReadToEndAsync();
            _viewModel.SetStatus("Estilo local cargado (offline)");
        }
        catch (Exception ex)
        {
            _viewModel.SetStatus($"Error: {ex.Message}");
        }
    }
}
