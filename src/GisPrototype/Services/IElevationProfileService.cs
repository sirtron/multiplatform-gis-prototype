using GisPrototype.Models;

namespace GisPrototype.Services;

public interface IElevationProfileService
{
    int MaximumPointsPerRequest { get; }

    Task<IReadOnlyList<double>> GetElevationsAsync(
        IReadOnlyList<GeoCoordinate> coordinates,
        CancellationToken cancellationToken);
}
