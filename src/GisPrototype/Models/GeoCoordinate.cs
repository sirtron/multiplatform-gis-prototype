using System.Globalization;

namespace GisPrototype.Models;

public readonly record struct GeoCoordinate(double Latitude, double Longitude)
{
    public override readonly string ToString()
        => string.Format(
            CultureInfo.InvariantCulture,
            "GeoCoordinate {{ Latitude = {0}, Longitude = {1} }}",
            Latitude,
            Longitude);
}
