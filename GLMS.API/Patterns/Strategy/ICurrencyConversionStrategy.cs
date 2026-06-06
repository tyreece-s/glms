namespace GLMS.API.Patterns.Strategy;

/*
Strategy Pattern — 
-> Used for currency conversion logic.
-> Makes currency conversion algorithms interchangeable at runtime (Refactoring Guru, 2014a).
-> Adding a new currency - one new class + one DI line in Program.cs (Merwan Chinta, 2024).
*/

/*
ICurrencyConversionStrategy:
-> Defines the methods every currency conversion algorithm must implement (Refactoring Guru, 2014a).
-> CurrencyCode is the dictionary key used by the service to select the strategy at runtime (Merwan Chinta, 2024).
*/

public interface ICurrencyConversionStrategy
{
    string CurrencyCode { get; } // currency code this strategy handles, e.g. "USD" or "EUR" etc
    decimal Convert(decimal amount, decimal rate); // converts the given amount to ZAR using the provided exchange rate
}