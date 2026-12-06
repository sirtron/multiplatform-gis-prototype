using System;
using AutoFixture;
using FluentAssertions;
using GisPrototype.Models;
using Xunit;

namespace GisPrototype.Tests.Models;

/// <summary>
/// Unit tests for <see cref="GeoCoordinate"/>.
/// </summary>
public class GeoCoordinateTests
{
    private readonly Fixture _fixture = new();

    #region Constructor Tests

    [Theory]
    [AutoMoqData]
    public void Constructor_ValidCoordinates_CreatesInstance(double latitude, double longitude)
    {
        // Arrange
        latitude = Math.Clamp(latitude, -90, 90);
        longitude = NormalizeLongitude(longitude);

        // Act
        var coordinate = new GeoCoordinate(latitude, longitude);

        // Assert
        coordinate.Latitude.Should().Be(latitude);
        coordinate.Longitude.Should().Be(longitude);
    }

    [Fact]
    public void Constructor_WithEdgeCases_CreatesInstance()
    {
        // Act & Assert - Should not throw
        var coords = new[]
        {
            new GeoCoordinate(-90, -180),
            new GeoCoordinate(90, 180),
            new GeoCoordinate(0, 0),
            new GeoCoordinate(45.5, -120.5),
        };

        coords.Should().AllSatisfy(c =>
        {
            c.Latitude.Should().BeInRange(-90, 90);
            c.Longitude.Should().BeInRange(-180, 180);
        });
    }

    #endregion

    #region Equality Tests

    [Theory]
    [AutoMoqData]
    public void Equals_SameValues_ReturnsTrue(double latitude, double longitude)
    {
        // Arrange
        latitude = Math.Clamp(latitude, -90, 90);
        longitude = NormalizeLongitude(longitude);

        var coord1 = new GeoCoordinate(latitude, longitude);
        var coord2 = new GeoCoordinate(latitude, longitude);

        // Act & Assert
        coord1.Should().Be(coord2);
        (coord1 == coord2).Should().BeTrue();
        (coord1 != coord2).Should().BeFalse();
        coord1.GetHashCode().Should().Be(coord2.GetHashCode());
    }

    [Theory]
    [AutoMoqData]
    public void Equals_DifferentLatitude_ReturnsFalse(double latitude1, double latitude2, double longitude)
    {
        // Arrange
        latitude1 = Math.Clamp(latitude1, -90, 90);
        latitude2 = Math.Clamp(latitude2, -90, 90);
        longitude = NormalizeLongitude(longitude);

        if (Math.Abs(latitude1 - latitude2) < double.Epsilon)
            latitude2 = latitude1 + 1; // Ensure difference

        var coord1 = new GeoCoordinate(latitude1, longitude);
        var coord2 = new GeoCoordinate(latitude2, longitude);

        // Act & Assert
        coord1.Should().NotBe(coord2);
        (coord1 == coord2).Should().BeFalse();
        (coord1 != coord2).Should().BeTrue();
    }

    [Theory]
    [AutoMoqData]
    public void Equals_DifferentLongitude_ReturnsFalse(double latitude, double longitude1, double longitude2)
    {
        // Arrange
        latitude = Math.Clamp(latitude, -90, 90);
        longitude1 = NormalizeLongitude(longitude1);
        longitude2 = NormalizeLongitude(longitude2);

        if (Math.Abs(longitude1 - longitude2) < double.Epsilon)
            longitude2 = longitude1 + 1; // Ensure difference

        var coord1 = new GeoCoordinate(latitude, longitude1);
        var coord2 = new GeoCoordinate(latitude, longitude2);

        // Act & Assert
        coord1.Should().NotBe(coord2);
        (coord1 == coord2).Should().BeFalse();
        (coord1 != coord2).Should().BeTrue();
    }

    [Fact]
    public void Equals_Null_ReturnsFalse()
    {
        // Arrange
        var coordinate = _fixture.Create<GeoCoordinate>();

        // Act & Assert
        coordinate.Equals(null).Should().BeFalse();
        (coordinate == null).Should().BeFalse();
    }

    #endregion

    #region ToString Tests

    [Theory]
    [InlineAutoMoqData(0, 0, "GeoCoordinate { Latitude = 0, Longitude = 0 }")]
    [InlineAutoMoqData(45.5, -120.5, "GeoCoordinate { Latitude = 45.5, Longitude = -120.5 }")]
    [InlineAutoMoqData(-90, 180, "GeoCoordinate { Latitude = -90, Longitude = 180 }")]
    public void ToString_ReturnsExpectedFormat(double latitude, double longitude, string expected)
    {
        // Arrange
        var coordinate = new GeoCoordinate(latitude, longitude);

        // Act
        var result = coordinate.ToString();

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region Deconstruction Tests

    [Theory]
    [AutoMoqData]
    public void Deconstruct_ReturnsLatitudeAndLongitude(double latitude, double longitude)
    {
        // Arrange
        latitude = Math.Clamp(latitude, -90, 90);
        longitude = NormalizeLongitude(longitude);
        var coordinate = new GeoCoordinate(latitude, longitude);

        // Act
        var (lat, lon) = coordinate;

        // Assert
        lat.Should().Be(latitude);
        lon.Should().Be(longitude);
    }

    #endregion

    #region With Expression Tests (Record Struct)

    [Theory]
    [AutoMoqData]
    public void WithExpression_UpdatesLatitude(double latitude, double longitude, double newLatitude)
    {
        // Arrange
        latitude = Math.Clamp(latitude, -90, 90);
        longitude = NormalizeLongitude(longitude);
        newLatitude = Math.Clamp(newLatitude, -90, 90);
        var coordinate = new GeoCoordinate(latitude, longitude);

        // Act
        var updated = coordinate with { Latitude = newLatitude };

        // Assert
        updated.Latitude.Should().Be(newLatitude);
        updated.Longitude.Should().Be(longitude);
        coordinate.Latitude.Should().Be(latitude); // Original unchanged
    }

    [Theory]
    [AutoMoqData]
    public void WithExpression_UpdatesLongitude(double latitude, double longitude, double newLongitude)
    {
        // Arrange
        latitude = Math.Clamp(latitude, -90, 90);
        longitude = NormalizeLongitude(longitude);
        newLongitude = NormalizeLongitude(newLongitude);
        var coordinate = new GeoCoordinate(latitude, longitude);

        // Act
        var updated = coordinate with { Longitude = newLongitude };

        // Assert
        updated.Longitude.Should().Be(newLongitude);
        updated.Latitude.Should().Be(latitude);
        coordinate.Longitude.Should().Be(longitude); // Original unchanged
    }

    #endregion

    #region Helper Methods

    private static double NormalizeLongitude(double longitude)
    {
        var normalized = (longitude + 180) % 360;
        if (normalized < 0) normalized += 360;
        return normalized - 180;
    }

    #endregion
}