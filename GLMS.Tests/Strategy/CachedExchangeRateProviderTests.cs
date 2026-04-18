using GLMS.Web.Patterns.Strategy;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using FluentAssertions;

namespace GLMS.Tests.Strategy;

// Unit tests for CachedExchangeRateProvider.
// -> Mocks IExchangeRateProvider — no concrete class instantiation, no real HTTP calls.
// -> Verifies caching behaviour: cache misses, cache hits, independent pairs, and failure handling.
// (jpreese, n.d.) (Fluent Assertions, 2026) (Tripathi, 2024) (Round The Code, 2024)
public class CachedExchangeRateProviderTests
{
    // Creates a real in-memory cache —> lightweight, no shared state between tests.
    private static IMemoryCache CreateCache() =>
        new MemoryCache(new OptionsWrapper<MemoryCacheOptions>(new MemoryCacheOptions()));

    // Creates a logger —> required by constructor, output not asserted.
    private static ILogger<CachedExchangeRateProvider> CreateLogger() =>
        new Mock<ILogger<CachedExchangeRateProvider>>().Object;

    [Fact]
    // 1. Cache miss —> inner provider called once, result returned and stored in cache.
    public async Task GetRateAsync_CacheMiss_CallsInnerProviderAndCachesResult()
    {
        // Arrange: mock the interface directly —> no constructor issues.
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider
            .Setup(p => p.GetRateAsync("USD", "ZAR"))
            .ReturnsAsync(18.45m);

        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger()); // inject the mock provider

        // Act
        var result = await sut.GetRateAsync("USD", "ZAR");

        // Assert: correct rate returned
        result.Should().Be(18.45m);

        // Assert: inner provider called exactly once
        mockProvider.Verify(p => p.GetRateAsync("USD", "ZAR"), Times.Once);
    }

    [Fact]
    // 2. Cache hit —> second call within TTL must not call inner provider again.
    public async Task GetRateAsync_CacheHit_DoesNotCallInnerProvider()
    {
        // Arrange
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider
            .Setup(p => p.GetRateAsync("USD", "ZAR"))
            .ReturnsAsync(18.45m);

        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger());

        // Act: call twice in a row
        await sut.GetRateAsync("USD", "ZAR");
        var result = await sut.GetRateAsync("USD", "ZAR");

        // Assert: correct rate still returned
        result.Should().Be(18.45m);

        // Assert: inner provider only called once across both calls
        mockProvider.Verify(p => p.GetRateAsync("USD", "ZAR"), Times.Once);
    }

    [Fact]
    // 3. Different currency pairs cached independently —> USD:ZAR and EUR:ZAR use separate cache keys.
    public async Task GetRateAsync_DifferentPairs_CachedIndependently()
    {
        // Arrange
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider.Setup(p => p.GetRateAsync("USD", "ZAR")).ReturnsAsync(18.45m);
        mockProvider.Setup(p => p.GetRateAsync("EUR", "ZAR")).ReturnsAsync(20.12m);

        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger());

        // Act
        var usdRate = await sut.GetRateAsync("USD", "ZAR");
        var eurRate = await sut.GetRateAsync("EUR", "ZAR");

        // Assert: each pair returns its own correct rate
        usdRate.Should().Be(18.45m);
        eurRate.Should().Be(20.12m);

        // Assert: inner provider called once per pair
        mockProvider.Verify(p => p.GetRateAsync("USD", "ZAR"), Times.Once);
        mockProvider.Verify(p => p.GetRateAsync("EUR", "ZAR"), Times.Once);
    }

    [Fact]
    // 4. API fails with empty cache —> exception must propagate to the caller.
    public async Task GetRateAsync_ApiFailsWithNoCache_ThrowsException()
    {
        // Arrange
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider
            .Setup(p => p.GetRateAsync("USD", "ZAR"))
            .ThrowsAsync(new InvalidOperationException("API is down."));

        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger());

        // Act & Assert: exception must be thrown
        await sut.Invoking(s => s.GetRateAsync("USD", "ZAR"))
            .Should().ThrowAsync<InvalidOperationException>();
    }
}

// References:
// - Fluent Assertions. (2026). Exceptions. [online] Available at: https://fluentassertions.com/exceptions/ [Accessed 17 Apr. 2026].
// - jpreese (n.d.). Best practices for writing unit tests - .NET. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices [Accessed 18 Apr. 2026].
// - Round The Code. (2024). How to use Moq for mocking objects with xUnit and .NET. [online] Available at: https://www.roundthecode.com/dotnet-tutorials/moq-mocking-objects-xunit-dotnet [Accessed 18 Apr. 2026].
// - Tripathi, P. (2024). Test Driven Development: Principles, Practices, and Pragmatic Implementation. [online] Medium. Available at: https://medium.com/@tripathi.pratul/test-driven-development-a27cbea53360 [Accessed 17 Apr. 2026].