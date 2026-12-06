using AutoFixture;
using AutoFixture.AutoMoq;
using AutoFixture.Xunit2;

namespace GisPrototype.Tests.AutoFixture;

/// <summary>
/// Custom AutoData attribute that configures AutoFixture with AutoMoq customization.
/// This provides automatic mocking of interfaces and recursive specimen building.
/// </summary>
public class AutoMoqDataAttribute : AutoDataAttribute
{
    public AutoMoqDataAttribute()
        : base(() => new Fixture().Customize(new AutoMoqCustomization
        {
            ConfigureMembers = true,
            GenerateDelegates = true
        }))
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