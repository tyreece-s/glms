namespace GLMS.API.Patterns.Strategy;

/*
IExchangeRateProvider:
-> Abstracts the exchange rate data source — both ExchangeRateApiProvider and CachedExchangeRateProvider implement this (Barbieri, 2024).
*/

public interface IExchangeRateProvider
{
    // Fetches the exchange rate from 'fromCurrency' to 'toCurrency', e.g. USD to ZAR
    // -> Async because to avoid blocking threads during API calls (BillWagner, n.d.)
    Task<decimal> GetRateAsync(string fromCurrency, string toCurrency);
}