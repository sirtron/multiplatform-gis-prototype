using System;
using AutoFixture;
using FluentAssertions;
using GisPrototype.Models;
using Xunit;

namespace GisPrototype.Tests.Models;

/// <summary>
/// Unit tests for <see cref="ElevationSample"/>.
/// </summary>
public class ElevationSampleTests
{
    private readonly Fixture _fixture = new();

    #region Constructor Tests

    [Theory]
    [AutoMoqData]
    public void Constructor_ValidValues_CreatesInstance(double distanceMeters, double elevationMeters)
    {
        // Act
        var sample = new ElevationSample(distanceMeters, elevationMeters);

        // Assert
        sample.DistanceMeters.Should().Be(distanceMeters);
        sample.ElevationMeters.Should().Be(elevationMeters);
    }

    [Fact]
    public void Constructor_WithEdgeCases_CreatesInstance()
    {
        // Act & Assert - Should not throw
        var samples = new[]
        {
            new ElevationSample(0, 0),
            new ElevationSample(1000, 500),
            new ElevationSample(double.MaxValue, double.MinValue),
            new ElevationSample(double.NaN, double.PositiveInfinity),
        };

        samples.Should().AllSatisfy(s =>
        {
            s.DistanceMeters.Should().Be(s.DistanceMeters); // NaN check
            s.ElevationMeters.Should().Be(s.ElevationMeters);
        });
    }

    #endregion

    #region Equality Tests

    [Theory]
    [AutoMoqData]
    public void Equals_SameValues_ReturnsTrue(double distance, double elevation)
    {
        // Arrange
        var sample1 = new ElevationSample(distance, elevation);
        var sample2 = new ElevationSample(distance, elevation);

        // Act & Assert
        sample1.Should().Be(sample2);
        (sample1 == sample2).Should().BeTrue();
        (sample1 != sample2).Should().BeFalse();
        sample1.GetHashCode().Should().Be(sample2.GetHashCode());
    }

    [Theory]
    [AutoMoqData]
    public void Equals_DifferentDistance_ReturnsFalse(double distance1, double distance2, double elevation)
    {
        // Arrange
        if (Math.Abs(distance1 - distance2) < double.Epsilon)
            distance2 = distance1 + 1;

        var sample1 = new ElevationSample(distance1, elevation);
        var sample2 = new ElevationSample(distance2, elevation);

        // Act & Assert
        sample1.Should().NotBe(sample2);
        (sample1 == sample2).Should().BeFalse();
        (sample1 != sample2).Should().BeTrue();
    }

    [Theory]
    [AutoMoqData]
    public void Equals_DifferentElevation_ReturnsFalse(double distance, double elevation1, double elevation2)
    {
        // Arrange
        if (Math.Abs(elevation1 - elevation2) < double.Epsilon)
            elevation2 = elevation1 + 1;

        var sample1 = new ElevationSample(distance, elevation1);
        var sample2 = new ElevationSample(distance, elevation2);

        // Act & Assert
        sample1.Should().NotBe(sample2);
        (sample1 == sample2).Should().BeFalse();
        (sample1 != sample2).Should().BeTrue();
    }

    [Fact]
    public void Equals_Null_ReturnsFalse()
    {
        // Arrange
        var sample = _fixture.Create<ElevationSample>();

        // Act & Assert
        sample.Equals(null).Should().BeFalse();
        (sample == null).Should().BeFalse();
    }

    #endregion

    #region ToString Tests

    [Theory]
    [InlineAutoMoqData(0, 0, "ElevationSample { DistanceMeters = 0, ElevationMeters = 0 }")]
    [InlineAutoMoqData(1000, 500, "ElevationSample { DistanceMeters = 1000, ElevationMeters = 500 }")]
    [InlineAutoMoqData(1500.5, -100.25, "ElevationSample { DistanceMeters = 1500.5, ElevationMeters = -100.25 }")]
    public void ToString_ReturnsExpectedFormat(double distance, double elevation, string expected)
    {
        // Arrange
        var sample = new ElevationSample(distance, elevation);

        // Act
        var result = sample.ToString();

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region Deconstruction Tests

    [Theory]
    [AutoMoqData]
    public void Deconstruct_ReturnsDistanceAndElevation(double distance, double elevation)
    {
        // Arrange
        var sample = new ElevationSample(distance, elevation);

        // Act
        var (dist, elev) = sample;

        // Assert
        dist.Should().Be(distance);
        elev.Should().Be(elevation);
    }

    #endregion

    #region With Expression Tests (Record Struct)

    [Theory]
    [AutoMoqData]
    public void WithExpression_UpdatesDistance(double distance, double elevation, double newDistance)
    {
        // Arrange
        var sample = new ElevationSample(distance, elevation);

        // Act
        var updated = sample with { DistanceMeters = newDistance };

        // Assert
        updated.DistanceMeters.Should().Be(newDistance);
        updated.ElevationMeters.Should().Be(elevation);
        sample.DistanceMeters.Should().Be(distance); // Original unchanged
    }

    [Theory]
    [AutoMoqData]
    public void WithExpression_UpdatesElevation(double distance, double elevation, double newElevation)
    {
        // Arrange
        var sample = new ElevationSample(distance, elevation);

        // Act
        var updated = sample with { ElevationMeters = newElevation };

        // Assert
        updated.ElevationMeters.Should().Be(newElevation);
        updated.DistanceMeters.Should().Be(distance);
        sample.ElevationMeters.Should().Be(elevation); // Original unchanged
    }

    #endregion
}