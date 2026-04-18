namespace GLMS.Web.Patterns.Strategy;

// This Interface provides Abstraction over any exchange rate data source
// -> API provider and the cached decorator implement this interface.
// -> DI swaps implementations without changing the service that depends on it
// -> Tests can mock this interface without hitting a real API.
// (Refactoring Guru, 2014a) (Round The Code, 2024)
public interface IExchangeRateProvider
{
    // Returns the conversion rate between two currency pairs.
    // -> e.g. GetRateAsync("USD", "ZAR") returns e.g. 16.39
    // -> Task<decimal> makes this async - the thread is not blocked while waiting for the API response. (BillWagner, n.d.)
    Task<decimal> GetRateAsync(string fromCurrency, string toCurrency);
}

// References:
// - Refactoring Guru (2014a). Design Patterns: Strategy in C#. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy/csharp/example [Accessed 18 Apr. 2026].
// - Round The Code. (2024). How to use Moq for mocking objects with xUnit and .NET. [online] Available at: https://www.roundthecode.com/dotnet-tutorials/moq-mocking-objects-xunit-dotnet [Accessed 18 Apr. 2026].