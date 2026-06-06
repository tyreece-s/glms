using GLMS.API.Patterns.Strategy;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using FluentAssertions;

namespace GLMS.Tests.Strategy;

/*
CachedExchangeRateProviderTests:
—> Tests the Decorator Cache which wraps the real API provider with an in-memory cache (Barbieri, 2024).
-> The inner provider is a Moq object, which lets the tests count exactly how many times the real API 
   would have been called (Round The Code, 2024).
-> Covers cold-start behaviour, cache hits within the TTL, per-pair isolation, TTL eviction, and the 
   stale-cache fallback that keeps the app working when the external API is down (Barbieri, 2024).
 */

public class CachedExchangeRateProviderTests
{
    // Helper which creates a real IMemoryCache with no shared state between tests (tdykstra, 2025b)
    private static IMemoryCache CreateCache() =>
        new MemoryCache(new OptionsWrapper<MemoryCacheOptions>(new MemoryCacheOptions()));

    // Helper which creates a plain logger
    private static ILogger<CachedExchangeRateProvider> CreateLogger() =>
        new Mock<ILogger<CachedExchangeRateProvider>>().Object;

    // TESTS

    // 1. The first call for a currency pair hits the inner provider and stores the rate in the cache.
    [Fact]
    public async Task GetRateAsync_CacheMiss_CallsInnerProviderAndCachesResult()
    {
        // Arrange: mock the inner provider and tell it to return a fixed rate.
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider
            .Setup(p => p.GetRateAsync("USD", "ZAR"))
            .ReturnsAsync(18.45m);

        // Arrange: wrap the mock with the decorator under test
        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger());

        // Act: ask for the rate, cache is empty, so the inner call must run
        var result = await sut.GetRateAsync("USD", "ZAR");

        // Assert: the rate returned matches what the inner provider produced.
        result.Should().Be(18.45m);

        // Assert: the inner provider was called exactly once.
        mockProvider.Verify(p => p.GetRateAsync("USD", "ZAR"), Times.Once);
    }

    // 2. A second call for the same pair within the cache window does not call the inner provider again.
    [Fact]
    public async Task GetRateAsync_CacheHit_DoesNotCallInnerProvider()
    {
        // Inner provider returns a rate for USD:ZAR.
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider
            .Setup(p => p.GetRateAsync("USD", "ZAR"))
            .ReturnsAsync(18.45m);

        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger());

        // First call fills the cache, second call should read from the cache.
        await sut.GetRateAsync("USD", "ZAR");
        var result = await sut.GetRateAsync("USD", "ZAR");

        // The rate is still correct on the second call.
        result.Should().Be(18.45m);

        // Inner provider only ran once across both calls.
        mockProvider.Verify(p => p.GetRateAsync("USD", "ZAR"), Times.Once);
    }

    // 3. Different currency pairs are cached under different keys and do not overwrite each other.
    [Fact]
    public async Task GetRateAsync_DifferentPairs_CachedIndependently()
    {
        // Two distinct rates for two distinct currency pairs.
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider.Setup(p => p.GetRateAsync("USD", "ZAR")).ReturnsAsync(18.45m);
        mockProvider.Setup(p => p.GetRateAsync("EUR", "ZAR")).ReturnsAsync(20.12m);

        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger());

        // Fetch both rates one after the other.
        var usdRate = await sut.GetRateAsync("USD", "ZAR");
        var eurRate = await sut.GetRateAsync("EUR", "ZAR");

        // Each pair keeps its own value — caching USD did not corrupt EUR.
        usdRate.Should().Be(18.45m);
        eurRate.Should().Be(20.12m);

        // Inner provider was called exactly once per pair.
        mockProvider.Verify(p => p.GetRateAsync("USD", "ZAR"), Times.Once);
        mockProvider.Verify(p => p.GetRateAsync("EUR", "ZAR"), Times.Once);
    }

    // 4. If there is nothing in the cache and the inner provider fails
    [Fact]
    public async Task GetRateAsync_ApiFailsWithNoCache_ThrowsException()
    {
        // Inner provider throws to simulate a failure (API down, cache empty).
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider
            .Setup(p => p.GetRateAsync("USD", "ZAR"))
            .ThrowsAsync(new InvalidOperationException("API is down."));

        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger());

        // no cached value to fall back on, the exception must surface to the caller.
        await sut.Invoking(s => s.GetRateAsync("USD", "ZAR"))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    // 5. Once the cache entry is gone, the next call goes back to the inner provider.
    [Fact]
    public async Task GetRateAsync_AfterCacheEviction_CallsInnerProviderAgain()
    {
        // Inner provider returns a fixed rate for USD:ZAR.
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider
            .Setup(p => p.GetRateAsync("USD", "ZAR"))
            .ReturnsAsync(18.45m);

        // Keep a reference to the cache so the test can evict the entry directly.
        var cache = CreateCache();
        var sut = new CachedExchangeRateProvider(mockProvider.Object, cache, CreateLogger());

        // First call fills the cache.
        await sut.GetRateAsync("USD", "ZAR");

        // Simulate the TTL firing by removing the entry manually
        cache.Remove("rate:USD:ZAR");

        // Next call must go back to the inner provider because the cache is empty again.
        var secondResult = await sut.GetRateAsync("USD", "ZAR");

        // Rate is still correct after the refresh.
        secondResult.Should().Be(18.45m);

        // Inner provider was called twice in total — once before eviction, once after.
        mockProvider.Verify(p => p.GetRateAsync("USD", "ZAR"), Times.Exactly(2));
    }

    // 6. If the inner provider fails but a previously cached rate exists, that cached rate is returned instead of throwing.
    [Fact]
    public async Task GetRateAsync_ApiFailsAfterCached_ReturnsCachedValueWithoutThrowing()
    {
        // SetupSequence lets the first call succeed and all later calls throw (Emrah Kondur, 2025)
        var mockProvider = new Mock<IExchangeRateProvider>();
        mockProvider
            .SetupSequence(p => p.GetRateAsync("USD", "ZAR"))
            .ReturnsAsync(18.45m)
            .ThrowsAsync(new InvalidOperationException("API is down."));

        var sut = new CachedExchangeRateProvider(mockProvider.Object, CreateCache(), CreateLogger());

        // Populate the cache with the first, successful call.
        await sut.GetRateAsync("USD", "ZAR");

        // Second call — the inner provider would throw, but the cached value should be returned instead.
        Func<Task<decimal>> act = async () => await sut.GetRateAsync("USD", "ZAR");

        // No exception surfaces and the cached rate is handed back to the caller.
        (await act.Should().NotThrowAsync()).Which.Should().Be(18.45m);
    }
}