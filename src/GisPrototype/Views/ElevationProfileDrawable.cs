using System.Globalization;
using GisPrototype.Models;
using Microsoft.Maui.Graphics;

namespace GisPrototype.Views;

public sealed class ElevationProfileDrawable : IDrawable
{
    private IReadOnlyList<ElevationSample> _samples = Array.Empty<ElevationSample>();

    public void SetSamples(IReadOnlyList<ElevationSample> samples) => _samples = samples;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        const int horizontalDivisions = 4;
        const float leftPadding = 52;
        const float rightPadding = 12;
        const float topPadding = 12;
        const float bottomPadding = 32;

        var left = dirtyRect.Left + leftPadding;
        var right = dirtyRect.Right - rightPadding;
        var top = dirtyRect.Top + topPadding;
        var bottom = dirtyRect.Bottom - bottomPadding;

        if (right <= left || bottom <= top)
            return;

        var minimumElevation = _samples.Count == 0 ? 0 : _samples.Min(sample => sample.ElevationMeters);
        var maximumElevation = _samples.Count == 0 ? 1 : _samples.Max(sample => sample.ElevationMeters);
        if (minimumElevation == maximumElevation)
        {
            var padding = Math.Max(10, Math.Abs(minimumElevation) * 0.03);
            minimumElevation -= padding;
            maximumElevation += padding;
        }

        var distanceMeters = _samples.Count == 0
            ? 0
            : _samples.Max(sample => sample.DistanceMeters);

        canvas.FontSize = 10;
        canvas.FontColor = Color.FromArgb("#52606D");
        canvas.StrokeColor = Color.FromArgb("#D9E2EC");
        canvas.StrokeSize = 1;

        for (var division = 0; division <= horizontalDivisions; division++)
        {
            var fraction = division / (float)horizontalDivisions;
            var y = top + (bottom - top) * fraction;
            var elevation = maximumElevation - (maximumElevation - minimumElevation) * fraction;
            canvas.DrawLine(left, y, right, y);
            canvas.DrawString(
                elevation.ToString("F0", CultureInfo.InvariantCulture),
                dirtyRect.Left,
                y - 8,
                left - dirtyRect.Left - 6,
                16,
                HorizontalAlignment.Right,
                VerticalAlignment.Center);
        }

        for (var tick = 0; tick <= 2; tick++)
        {
            var fraction = tick / 2f;
            var x = left + (right - left) * fraction;
            var distance = distanceMeters * fraction / 1000;
            canvas.DrawString(
                distance.ToString("F1", CultureInfo.InvariantCulture),
                x - 28,
                bottom + 7,
                56,
                16,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);
        }

        if (_samples.Count == 0)
            return;

        var elevationRange = maximumElevation - minimumElevation;
        var previousX = left;
        var previousY = bottom - (float)((_samples[0].ElevationMeters - minimumElevation) / elevationRange) * (bottom - top);

        canvas.StrokeColor = Color.FromArgb("#0284C7");
        canvas.StrokeSize = 3;

        for (var index = 1; index < _samples.Count; index++)
        {
            var sample = _samples[index];
            var distanceFraction = distanceMeters <= 0 ? 0 : sample.DistanceMeters / distanceMeters;
            var x = left + (float)distanceFraction * (right - left);
            var y = bottom - (float)((sample.ElevationMeters - minimumElevation) / elevationRange) * (bottom - top);
            canvas.DrawLine(previousX, previousY, x, y);
            previousX = x;
            previousY = y;
        }
    }
}
