# Unit Testing Guidelines

This document describes the unit testing standards for this repository, based on [Microsoft's unit testing guidelines](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices) and adapted for our tech stack.

## Principles

- **Fast**: Tests run in milliseconds, not seconds. No I/O, no network, no real databases.
- **Isolated**: Each test runs independently; no shared state between tests.
- **Deterministic**: Same input always produces same output. No flaky tests.
- **Self-validating**: Tests pass or fail without human interpretation.
- **Readable**: Test names and structure clearly express intent.

## Project Structure

```
tests/
└── GisPrototype.Tests/
    ├── GisPrototype.Tests.csproj
    ├── ViewModels/
    │   └── MainPageViewModelTests.cs
    ├── Services/
    │   └── OpenMeteoElevationProfileServiceTests.cs
    ├── Models/
    │   ├── GeoCoordinateTests.cs
    │   └── ElevationSampleTests.cs
    └── AutoFixture/
        └── AutoMoqDataAttribute.cs
```

- Test project targets `net10.0` (no MAUI/UI dependencies).
- Mirror the source namespace structure under `GisPrototype.Tests`.
- Name test classes as `{ClassUnderTest}Tests`.
- One test file per production class.

## Naming Conventions

### Test Methods

Use the **MethodName_Scenario_ExpectedBehavior** pattern:

```csharp
[Fact]
public void ToggleProfileSelection_WhenNotSelecting_EntersSelectionMode()

[Theory]
[InlineAutoMoqData(0, 0, 0, 0, 0)]
public void CalculateDistanceMeters_KnownCoordinates_ReturnsExpectedDistance(...)
```

| Part | Description |
|------|-------------|
| `MethodName` | Name of the method/property/command under test |
| `Scenario` | Precondition or input context (`When...`, `With...`, `Given...`) |
| `ExpectedBehavior` | Expected outcome (`Returns...`, `Throws...`, `Updates...`) |

### Test Classes

```csharp
public class MainPageViewModelTests      // ✓ Correct
public class TestMainPageViewModel       // ✗ Avoid "Test" prefix
public class MainPageViewModel_Tests     // ✗ Avoid underscore
```

## Dependencies

| Package | Purpose | Version |
|---------|---------|---------|
| `xunit` | Test framework | 2.9+ |
| `xunit.runner.visualstudio` | VS/test runner integration | 3.0+ |
| `Moq` | Mocking framework | 4.20+ |
| `AutoFixture` | Test data generation | 4.18+ |
| `AutoFixture.AutoMoq` | Auto-mocking integration | 4.18+ |
| `AutoFixture.Xunit2` | xUnit integration | 4.18+ |
| `FluentAssertions` | Readable assertions | 6.12+ |

## AutoFixture + AutoMoq Setup

Use the custom `AutoMoqDataAttribute` for theories:

```csharp
using GisPrototype.Tests.AutoFixture;

[Theory]
[AutoMoqData]
public void MyTest(GeoCoordinate coordinate, double elevation)
{
    // coordinate and elevation are auto-generated
    // Dependencies of the SUT are auto-mocked
}
```

For inline values combined with auto-generated data:

```csharp
[Theory]
[InlineAutoMoqData(45.0, -120.0)]
public void MyTest(double lat, double lon, GeoCoordinate otherCoordinate)
{
    // lat/lon are fixed; otherCoordinate is auto-generated
}
```

**Never** create `new Fixture()` inside a test method. Use the attribute or a shared fixture in the constructor.

## Test Organization

### Arrange-Act-Assert (AAA)

Structure every test with clear sections:

```csharp
[Fact]
public void MapClicked_SecondClick_CreatesProfileAndRequestsElevation()
{
    // Arrange
    var start = _fixture.Create<GeoCoordinate>();
    var end = _fixture.Create<GeoCoordinate>();
    var elevations = _fixture.CreateMany<double>(5).ToArray();

    _mockElevationService
        .Setup(s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync(elevations);

    _viewModel.ToggleProfileSelectionCommand.Execute(null);
    _viewModel.MapClickedCommand.Execute(start);

    // Act
    _viewModel.MapClickedCommand.Execute(end);

    // Assert
    _viewModel.ProfileLine.Should().HaveCount(2);
    _viewModel.IsProfilePanelVisible.Should().BeTrue();
    _mockElevationService.Verify(...);
}
```

### Constructor for Shared Setup

Put common mocks and SUT creation in the test class constructor:

```csharp
public class MainPageViewModelTests
{
    private readonly Mock<IElevationProfileService> _mockElevationService;
    private readonly MainPageViewModel _viewModel;
    private readonly Fixture _fixture;

    public MainPageViewModelTests()
    {
        _fixture = new Fixture().Customize(new AutoMoqCustomization());
        _mockElevationService = new Mock<IElevationProfileService>();
        _mockElevationService.SetupGet(s => s.MaximumPointsPerRequest).Returns(100);
        _viewModel = new MainPageViewModel(_mockElevationService.Object);
    }
    // ...
}
```

## Assertions

Use **FluentAssertions** for readability:

```csharp
// ✓ Preferred
result.Should().Be(42);
collection.Should().HaveCount(3).And.ContainInOrder(1, 2, 3);
action.Should().Throw<ArgumentNullException>().WithParameterName("value");
await task.Should().CompleteWithinAsync(TimeSpan.FromSeconds(1));

// ✗ Avoid
Assert.Equal(42, result);
Assert.Throws<ArgumentNullException>(() => action());
```

## Mocking Guidelines

### Mock Interfaces, Not Concrete Types

```csharp
// ✓
var mock = new Mock<IElevationProfileService>();

// ✗
var mock = new Mock<OpenMeteoElevationProfileService>(); // Don't mock concrete classes
```

### Verify Behavior, Not Implementation

```csharp
// ✓ Verify the service was called with correct parameters
_mockElevationService.Verify(
    s => s.GetElevationsAsync(
        It.Is<IReadOnlyList<GeoCoordinate>>(c => c.Count == 2),
        It.IsAny<CancellationToken>()),
    Times.Once);

// ✗ Avoid verifying internal implementation details
_mockElevationService.Verify(s => s.SomePrivateMethod(), Times.Never);
```

### Setup Return Values for Happy Path

```csharp
_mockElevationService
    .Setup(s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync([100.0, 200.0, 150.0]);
```

### Setup Exceptions for Error Paths

```csharp
_mockElevationService
    .Setup(s => s.GetElevationsAsync(It.IsAny<IReadOnlyList<GeoCoordinate>>(), It.IsAny<CancellationToken>()))
    .ThrowsAsync(new HttpRequestException("Network error"));
```

## Testing Async Code

- Always `await` async test methods.
- Use `async Task` (not `async void`) for test methods.
- For fire-and-forget commands, add a small delay or use `Task.Delay` to let the async operation complete:

```csharp
[Fact]
public async Task LoadElevationProfileAsync_ServiceThrows_UpdatesErrorStatus()
{
    // Arrange...
    _viewModel.MapClickedCommand.Execute(end);

    // Act - wait for async void command to complete
    await Task.Delay(100);

    // Assert
    _viewModel.ElevationStatus.Should().Contain("Error");
}
```

## Testing Private Methods

Use reflection sparingly for private methods that contain critical logic (e.g., coordinate math):

```csharp
var method = typeof(MainPageViewModel).GetMethod(
    "CalculateDistanceMeters",
    BindingFlags.NonPublic | BindingFlags.Static);
var result = (double)method!.Invoke(null, [start, end])!;
result.Should().BeApproximately(expected, tolerance);
```

Prefer testing via public API when possible.

## Testing Record Structs (Models)

For `record struct` models (`GeoCoordinate`, `ElevationSample`):

1. Test constructor with valid and edge-case values
2. Test equality (value semantics)
3. Test `ToString()` format
4. Test deconstruction
4. Test `with` expressions

```csharp
[Theory]
[AutoMoqData]
public void Equals_SameValues_ReturnsTrue(double lat, double lon)
{
    var c1 = new GeoCoordinate(lat, lon);
    var c2 = new GeoCoordinate(lat, lon);
    c1.Should().Be(c2);        // Value equality
    (c1 == c2).Should().BeTrue(); // Operator overload
    c1.GetHashCode().Should().Be(c2.GetHashCode());
}
```

## HTTP Client Testing

For services using `HttpClient`, mock `HttpMessageHandler`:

```csharp
private readonly Mock<HttpMessageHandler> _mockHttpHandler;
private readonly HttpClient _httpClient;
private readonly OpenMeteoElevationProfileService _service;

public OpenMeteoElevationProfileServiceTests()
{
    _mockHttpHandler = new Mock<HttpMessageHandler>();
    _httpClient = new HttpClient(_mockHttpHandler.Object)
    {
        BaseAddress = new Uri("https://api.open-meteo.com/")
    };
    _service = new OpenMeteoElevationProfileService(_httpClient);
}

private void SetupHttpResponse(HttpStatusCode statusCode, string content)
{
    var response = new HttpResponseMessage(statusCode)
    {
        Content = new StringContent(content)
    };

    _mockHttpHandler.Protected()
        .Setup<Task<HttpResponseMessage>>(
            "SendAsync",
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>())
        .ReturnsAsync(response);
}
```

## Running Tests

```bash
# Run all tests
dotnet test tests/GisPrototype.Tests/GisPrototype.Tests.csproj

# Run with coverage
dotnet test tests/GisPrototype.Tests/GisPrototype.Tests.csproj --collect:"XPlat Code Coverage"

# Run specific test class
dotnet test --filter "FullyQualifiedName~MainPageViewModelTests"

# Run with verbose output
dotnet test -v n
```

## CI Integration

Tests run automatically on push/PR via GitHub Actions. Ensure:

1. All tests pass before merging.
2. Coverage doesn't decrease significantly.
3. No flaky tests (investigate and fix immediately).

## Anti-Patterns to Avoid

| Anti-Pattern | Why It's Bad | Fix |
|--------------|--------------|-----|
| `Assert.True(result == expected)` | Poor failure messages | `result.Should().Be(expected)` |
| Testing multiple scenarios in one test | Hard to diagnose failures | One assertion concept per test |
| Shared mutable state between tests | Flaky, order-dependent tests | Fresh setup per test (constructor) |
| `Thread.Sleep` in tests | Slow, unreliable | `await Task.Delay` or proper async |
| Mocking `DbContext`/`HttpClient` directly | Brittle, tests implementation | Use in-memory providers or `HttpMessageHandler` |
| Testing private methods excessively | Couples tests to implementation | Test via public API; extract to service if complex |

## Updating Guidelines

When adding new testing patterns or tools:

1. Update this document.
2. Add examples to relevant test files.
3. Communicate changes to the team.

---

*Based on: [Microsoft Unit Testing Best Practices](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices), [xUnit Patterns](https://xunit.net/), [AutoFixture Cheat Sheet](https://github.com/AutoFixture/AutoFixture/wiki/Cheat-Sheet), [FluentAssertions Documentation](https://fluentassertions.com/)*