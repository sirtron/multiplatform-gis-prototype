using System.Globalization;

namespace GisPrototype.Models;

public readonly record struct ElevationSample(double DistanceMeters, double ElevationMeters)
{
    public override readonly string ToString()
        => string.Format(
            CultureInfo.InvariantCulture,
            "ElevationSample {{ DistanceMeters = {0}, ElevationMeters = {1} }}",
            DistanceMeters,
            ElevationMeters);
}
