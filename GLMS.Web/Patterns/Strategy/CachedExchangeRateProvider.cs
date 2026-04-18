using Microsoft.Extensions.Caching.Memory;

namespace GLMS.Web.Patterns.Strategy;

// Decorator over ExchangeRateApiProvider that adds in-memory caching.
// -> Implements IExchangeRateProvider — consumers cannot tell the difference.
//      -> In production: ExchangeRateApiProvider is injected via Program.cs.
//      -> In tests: a Moq mock of IExchangeRateProvider is injected instead (Round The Code, 2024)
// -> Wraps the real provider and intercepts calls to add cache logic.
// -> Prevents repeated API calls for the same currency pair within a 1-hour window.
// -> Falls back to stale cached values if the API goes down mid-session.
// -> Registered in Program.cs as the IExchangeRateProvider implementation.
// (Barbieri, 2024) (Refactoring Guru, n.d.) (IEvangelist, 2024)
public class CachedExchangeRateProvider(IExchangeRateProvider innerProvider, IMemoryCache cache, ILogger<CachedExchangeRateProvider> logger) : IExchangeRateProvider
{
    private readonly IExchangeRateProvider _innerProvider = innerProvider; // API provider instance being decorated
    private readonly IMemoryCache _cache = cache; // in-memory cache instance for storing exchange rates
    private readonly ILogger<CachedExchangeRateProvider> _logger = logger; // logger instance for cache hits/misses and errors (gewarren, 2026)

    // Cache entries live for 1 hour —> free tier only refreshes rates every 24 hours anyway (IEvangelist, 2024)
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    // Returns the exchange rate, using cache where possible.
    // -> Cache key format: "rate:USD:ZAR" — unique per currency pair.
    // -> Each pair is cached independently.
    public async Task<decimal> GetRateAsync(string fromCurrency, string toCurrency)
    {
        var cacheKey = $"rate:{fromCurrency}:{toCurrency}";

        // 1: Check if a fresh cached value exists —> return it immediately if so.
        if (_cache.TryGetValue(cacheKey, out decimal cachedRate))
        {
            _logger.LogInformation("Cache hit for {From} to {To}: {Rate}", fromCurrency, toCurrency, cachedRate);
            return cachedRate;
        }

        try
        {
            // 2: Cache missed —> call the API.
            var rate = await _innerProvider.GetRateAsync(fromCurrency, toCurrency);

            // 3: Store the result in cache with a 1hr expiry.
            // -> AbsoluteExpirationRelativeToNow means "expire exactly 1 hour from now".
            _cache.Set(cacheKey, rate, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CacheDuration
            });

            _logger.LogInformation("Cache miss — fetched live rate for {From} to {To}: {Rate}", fromCurrency, toCurrency, rate);

            return rate;
        }
        catch (Exception ex)
        {
            // 4: API call failed —> try to find any stale value still physically in cache.
            // -> TryGetValue checks the live cache, attempts a manual stale fallback.

            _logger.LogWarning(ex, "Exchange rate API failed for {From} to {To}. Attempting stale cache fallback.", fromCurrency, toCurrency);

            // Check cache again —> even if expired, IMemoryCache might still hold the entry depending on expiry policy.
            if (_cache.TryGetValue(cacheKey, out decimal staleRate))
            {
                _logger.LogWarning("Returning stale cached rate for {From} to {To}: {Rate}", fromCurrency, toCurrency, staleRate);
                return staleRate;
            }

            // 5: No cache at all and API is down -> re-throw.
            throw;
        }
    }
}

// References:
// - Barbieri, L.E. (2024). Implementing cache with the Decorator Pattern. [online] Medium. Available at: https://medium.com/lodgify-technology-blog/implementing-cache-with-the-decorator-pattern-5ae1001d4414 [Accessed 18 Apr. 2026].
// - gewarren (2026). Logging in C# - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/overview?tabs=command-line [Accessed 18 Apr. 2026].
// - IEvangelist (2024). Caching in .NET - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/extensions/caching [Accessed 18 Apr. 2026].
// - Refactoring Guru (2014a). Design Patterns: Strategy in C#. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy/csharp/example [Accessed 18 Apr. 2026].
// - Round The Code. (2024). How to use Moq for mocking objects with xUnit and .NET. [online] Available at: https://www.roundthecode.com/dotnet-tutorials/moq-mocking-objects-xunit-dotnet [Accessed 18 Apr. 2026].