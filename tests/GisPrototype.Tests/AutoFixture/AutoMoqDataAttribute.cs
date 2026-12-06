using AutoFixture;
using AutoFixture.AutoMoq;
using AutoFixture.Xunit2;
using GisPrototype.Models;

namespace GisPrototype.Tests.AutoFixture;

/// <summary>
/// Custom AutoData attribute that configures AutoFixture with AutoMoq customization.
/// This provides automatic mocking of interfaces and recursive specimen building.
/// </summary>
public class AutoMoqDataAttribute : AutoDataAttribute
{
    public AutoMoqDataAttribute()
        : base(() =>
        {
            var fixture = new Fixture();
            fixture.Customize(new AutoMoqCustomization
            {
                ConfigureMembers = true,
                GenerateDelegates = true
            });
            fixture.Register<GeoCoordinate>(() => new GeoCoordinate(
                fixture.Create<double>() % 181 - 90,
                fixture.Create<double>() % 361 - 180));
            return fixture;
        })
    {
    }
}

/// <summary>
/// Inline AutoData attribute for tests that need specific inline data along with auto-generated data.
/// </summary>
public class InlineAutoMoqDataAttribute : InlineAutoDataAttribute
{
    public InlineAutoMoqDataAttribute(params object[] values)
        : base(new AutoMoqDataAttribute(), values)
    {
    }
}