using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using GisPrototype.Models;

namespace GisPrototype.Services;

public sealed class OpenMeteoElevationProfileService : IElevationProfileService
{
    private readonly HttpClient _httpClient;

    public OpenMeteoElevationProfileService(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    public int MaximumPointsPerRequest => 100;

    public async Task<IReadOnlyList<double>> GetElevationsAsync(
        IReadOnlyList<GeoCoordinate> coordinates,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(coordinates);

        if (coordinates.Count is < 1 || coordinates.Count > MaximumPointsPerRequest)
        {
            throw new ArgumentOutOfRangeException(
                nameof(coordinates),
                $"Open-Meteo accepts between 1 and {MaximumPointsPerRequest} coordinates per request.");
        }

        foreach (var coordinate in coordinates)
        {
            if (!double.IsFinite(coordinate.Latitude)
                || coordinate.Latitude is < -90 or > 90
                || !double.IsFinite(coordinate.Longitude)
                || coordinate.Longitude is < -180 or > 180)
            {
                throw new ArgumentOutOfRangeException(nameof(coordinates), "Coordinates must be valid WGS84 positions.");
            }
        }

        var latitude = string.Join(
            ",",
            coordinates.Select(coordinate => coordinate.Latitude.ToString("R", CultureInfo.InvariantCulture)));
        var longitude = string.Join(
            ",",
            coordinates.Select(coordinate => coordinate.Longitude.ToString("R", CultureInfo.InvariantCulture)));
        var requestUri = new Uri(
            $"v1/elevation?latitude={Uri.EscapeDataString(latitude)}&longitude={Uri.EscapeDataString(longitude)}",
            UriKind.Relative);

        using var response = await _httpClient.GetAsync(
            requestUri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        response.EnsureSuccessStatusCode();

        var payloadJson = await response.Content.ReadAsStringAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (payloadJson.Contains("NaN", StringComparison.OrdinalIgnoreCase)
            || payloadJson.Contains("Infinity", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Open-Meteo returned an incomplete or invalid elevation profile.");
        }

        var payload = JsonSerializer.Deserialize<ElevationResponse>(payloadJson);
        var elevations = payload?.Elevation;

        if (elevations is null
            || elevations.Length != coordinates.Count
            || elevations.Any(elevation => elevation is null || !double.IsFinite(elevation.Value)))
        {
            throw new InvalidDataException("Open-Meteo returned an incomplete or invalid elevation profile.");
        }

        return elevations.Select(elevation => elevation!.Value).ToArray();
    }

    private sealed class ElevationResponse
    {
        [JsonPropertyName("elevation")]
        public double?[]? Elevation { get; init; }
    }
}
