using System.ComponentModel;
using System.Text.Json;
using GeoJSON.Text.Feature;
using GisPrototype.Models;
using GisPrototype.ViewModels;
using GisPrototype.Views;
using Microsoft.Maui.Devices;
using MapLibreNative.Maui.Handlers.Geometry;

namespace GisPrototype;

public partial class MainPage : ContentPage
{
    private readonly MainPageViewModel _viewModel;
    private readonly ElevationProfileDrawable _elevationProfileDrawable = new();
    private readonly ProfilePreviewDrawable _profilePreviewDrawable = new();
    private Point? _pointerPosition;

    public MainPage(MainPageViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        ElevationChart.Drawable = _elevationProfileDrawable;
        _elevationProfileDrawable.SetSamples(_viewModel.ElevationSamples);
        ProfilePreview.Drawable = _profilePreviewDrawable;

        Map.MapClickCommand = new Command<LatLng>(coordinate =>
            _viewModel.MapClickedCommand.Execute(
                new GeoCoordinate(coordinate.Latitude, coordinate.Longitude)));
        Map.CameraMoveCommand = new Command(UpdateProfilePreview);
        var pointerGesture = new PointerGestureRecognizer();
        pointerGesture.PointerMoved += OnMapPointerMoved;
        Map.GestureRecognizers.Add(pointerGesture);
        Map.StyleLoaded += (_, _) => UpdateProfileLine();
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnMapPointerMoved(object? sender, PointerEventArgs e)
    {
        _pointerPosition = e.GetPosition(Map);
        UpdateProfilePreview();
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

        if (e.PropertyName is nameof(MainPageViewModel.ProfilePreviewStart)
            or nameof(MainPageViewModel.IsProfileSelectionActive))
            UpdateProfilePreview();
    }

    private void UpdateProfilePreview()
    {
        if (!_viewModel.IsProfileSelectionActive
            || _viewModel.ProfilePreviewStart is not { } start
            || _pointerPosition is not { } pointer)
        {
            ProfilePreview.IsVisible = false;
            return;
        }

        var (x, y) = Map.LatLngToScreenPoint(start.Latitude, start.Longitude);
        var density = DeviceDisplay.Current.MainDisplayInfo.Density;
        _profilePreviewDrawable.SetLine(
            new Point(x / density, y / density),
            pointer);
        ProfilePreview.IsVisible = true;
        ProfilePreview.Invalidate();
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

    private sealed class ProfilePreviewDrawable : IDrawable
    {
        private Point _start;
        private Point _end;

        public void SetLine(Point start, Point end)
        {
            _start = start;
            _end = end;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.StrokeColor = Color.FromArgb("#00C8FF");
            canvas.StrokeSize = 3;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeDashPattern = [1, 4];
            canvas.DrawLine(
                (float)_start.X,
                (float)_start.Y,
                (float)_end.X,
                (float)_end.Y);
        }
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
