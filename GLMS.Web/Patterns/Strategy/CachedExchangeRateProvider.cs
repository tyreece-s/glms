using Microsoft.Extensions.Caching.Memory;

namespace GLMS.Web.Patterns.Strategy;

/*
CachedExchangeRateProvider:
-> Decorator over ExchangeRateApiProvider — adds IMemoryCache with a 1-hour TTL (Barbieri, 2024).
-> Wraps the real provider and intercepts calls to add cache logic (Barbieri, 2024).
-> Registered in Program.cs as the IExchangeRateProvider implementation — wraps the real provider transparently (Refactoring Guru, n.d.).
-> On API failure, attempts a stale cache fallback before re-throwing (IEvangelist, 2024).
*/

public class CachedExchangeRateProvider(IExchangeRateProvider innerProvider, IMemoryCache cache, ILogger<CachedExchangeRateProvider> logger) : IExchangeRateProvider
{
    private readonly IExchangeRateProvider _innerProvider = innerProvider; // API provider instance being decorated
    private readonly IMemoryCache _cache = cache; // in-memory cache instance for storing exchange rates
    private readonly ILogger<CachedExchangeRateProvider> _logger = logger; // logger instance for cache hits/misses and errors (gewarren, 2026)

    // Cache entries live for 1 hour —> most free tier apis only refreshes rates every 24 hours anyway (IEvangelist, 2024) (Exchangerate-api.com, 2020)
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    // Returns the exchange rate, using cache where possible.
    // -> Cache key format: "rate:USD:ZAR" — unique per currency pair.
    // -> Each pair is cached independently.
    public async Task<decimal> GetRateAsync(string fromCurrency, string toCurrency)
    {
        var cacheKey = $"rate:{fromCurrency}:{toCurrency}"; // create cache key for this currency pair

        // 1 -> Check if a fresh cached value exists and return it
        if (_cache.TryGetValue(cacheKey, out decimal cachedRate))
        {
            _logger.LogInformation("Cache hit for {From} to {To}: {Rate}", fromCurrency, toCurrency, cachedRate); // log cache hit with rate value
            return cachedRate;
        }

        try
        {
            // 2 -> Cache missed so call the API.
            var rate = await _innerProvider.GetRateAsync(fromCurrency, toCurrency);

            // 3 -> Store the result in cache
            _cache.Set(cacheKey, rate, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CacheDuration // cache entry expires 1 hour after being set
            });

            _logger.LogInformation("Cache miss — fetched live rate for {From} to {To}: {Rate}", fromCurrency, toCurrency, rate); // log cache miss with fetched rate value

            return rate;
        }
        catch (Exception ex)
        {
            // 4 -> API call failed
            // -> Log the error and attempt a stale cache fallback before re-throwing

            _logger.LogWarning(ex, "Exchange rate API failed for {From} to {To}. Attempting stale cache fallback.", fromCurrency, toCurrency);

            // Try cache again even if expired
            if (_cache.TryGetValue(cacheKey, out decimal staleRate))
            {
                _logger.LogWarning("Returning stale cached rate for {From} to {To}: {Rate}", fromCurrency, toCurrency, staleRate);
                return staleRate;
            }

            // 6 -> Nothing in cache at all and API is down, throw exception
            throw;
        }
    }
}