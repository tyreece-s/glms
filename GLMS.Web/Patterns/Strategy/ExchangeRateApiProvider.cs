using System.Net.Http.Json;

namespace GLMS.Web.Patterns.Strategy;

// Concrete implementation of IExchangeRateProvider.
// -> Makes a HTTP GET request to the ExchangeRate-API Pair Conversion endpoint (Exchangerate-api.com, 2020)
// -> Reads API key and base URL from configuration (loaded from .env via DotNetEnv).
// -> Registered via AddHttpClient<ExchangeRateApiProvider>() in Program.cs.
// (Refactoring Guru, 2014a)
public class ExchangeRateApiProvider(HttpClient httpClient, IConfiguration configuration) : IExchangeRateProvider
{
    // variables to hold the injected HttpClient and configuration values (tdykstra, 2026)
    private readonly HttpClient _httpClient = httpClient;
    private readonly string _apiKey = configuration["ExchangeRateApiKey"]
            ?? throw new InvalidOperationException("ExchangeRateApiKey is missing from .env.");
    private readonly string _baseUrl = configuration["ExchangeRateBaseUrl"]
            ?? throw new InvalidOperationException("ExchangeRateBaseUrl is missing from .env.");

    // Method which fetches the live conversion rate between two ISO 4217 currency codes.
    // -> Builds the Pair endpoint URL: {baseUrl}{apiKey}/pair/{from}/{to}
    // -> e.g. https://v6.exchangerate-api.com/v6/<API_KEY>/pair/USD/ZAR
    // -> Deserializes the JSON response into ExchangeRateApiResponse DTO.
    // -> Throws exception if the API returns a non-success result or the request fails.
    // -> virtual allows Moq to override this method in tests without hitting the real API (BillWagner, n.d.)
    public virtual async Task<decimal> GetRateAsync(string fromCurrency, string toCurrency)
    {
        var url = $"{_baseUrl}{_apiKey}/pair/{fromCurrency}/{toCurrency}"; // create url

        try
        {
            // GetFromJsonAsync deserializes the JSON response body directly into DTO (gewarren, 2023)
            // -> Returns null if the response body is empty or cannot be parsed.
            var response = await _httpClient.GetFromJsonAsync<ExchangeRateApiResponse>(url) ?? throw new InvalidOperationException("Exchange rate API returned an empty response.");

            // The API sets result to "error" with an error-type field if something went wrong (Exchangerate-api.com, 2020)
            // -> e.g. invalid key, quota reached, unsupported currency code etc.
            if (response.Result != "success")
                throw new InvalidOperationException(
                    $"Exchange rate API returned a non-success result for {fromCurrency} to {toCurrency}.");

            return response.ConversionRate; // return the conversion rate from the API response DTO
        }
        catch (HttpRequestException ex)
        {
            // if network-level failure —> DNS error, timeout, no internet connection etc.
            throw new InvalidOperationException(
                $"Failed to reach the exchange rate API: {ex.Message}", ex);
        }
    }
}

// References:
// - BillWagner (n.d.). virtual - C# Reference. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/virtual [Accessed 18 Apr. 2026].
// - Exchangerate-api.com. (2020). ExchangeRate-API - Pair Data Request Type Documentation. [online] Available at: https://www.exchangerate-api.com/docs/pair-conversion-requests [Accessed 18 Apr. 2026].
// - gewarren (2023). How to deserialize JSON in C# - .NET. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/deserialization [Accessed 18 Apr. 2026].
// - Refactoring Guru (2014a). Design Patterns: Strategy in C#. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy/csharp/example [Accessed 18 Apr. 2026].
// - tdykstra (2026). Configuration in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].