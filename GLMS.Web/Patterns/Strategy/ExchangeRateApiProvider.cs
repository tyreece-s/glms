using System.Net.Http.Json;

namespace GLMS.Web.Patterns.Strategy;

/*
ExchangeRateApiProvider:
-> Concrete implementation of IExchangeRateProvider (Refactoring Guru, 2014c).
-> Fetches live exchange rates from a third-party API (Exchangerate-api.com, 2020) using HttpClient (Wilkinson, 2021).
-> HttpClient is injected via DI — AddHttpClient in Program.cs (tdykstra, 2024a).
-> API key and base URL read from configuration — missing values throw at startup, not at runtime (tdykstra, 2026).
-> GetRateAsync is virtual — allows Moq to override in tests without hitting the real API (Gal Ilinetsky, 2022)
*/

public class ExchangeRateApiProvider(HttpClient httpClient, IConfiguration configuration) : IExchangeRateProvider
{
    // variables to hold the injected HttpClient and configuration values (tdykstra, 2026)
    private readonly HttpClient _httpClient = httpClient;
    private readonly string _apiKey = configuration["ExchangeRateApiKey"]
            ?? throw new InvalidOperationException("ExchangeRateApiKey is missing from .env.");
    private readonly string _baseUrl = configuration["ExchangeRateBaseUrl"]
            ?? throw new InvalidOperationException("ExchangeRateBaseUrl is missing from .env.");

    // Method which fetches the live conversion rate between two ISO 4217 currency codes.
    public virtual async Task<decimal> GetRateAsync(string fromCurrency, string toCurrency)
    {
        var url = $"{_baseUrl}{_apiKey}/pair/{fromCurrency}/{toCurrency}"; // creates pair endpoint URL: {baseUrl}{apiKey}/pair/{from}/{to}

        try
        {
            // deserialise the JSON response body directly into DTO (gewarren, 2023)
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