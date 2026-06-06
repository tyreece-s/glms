namespace GLMS.API.Patterns.Strategy;

/*
EurToZarStrategy:
-> Concrete Strategy that converts a EUR amount to ZAR (Refactoring Guru, 2014a).
-> CurrencyCode "EUR" is the dictionary key ServiceRequestService uses to resolve this strategy at runtime.
*/

public class EurToZarStrategy : ICurrencyConversionStrategy
{
    public string CurrencyCode => "EUR";

    // Multiplies the EUR amount by the EUR-to-ZAR exchange rate.
    // -> e.g. Convert(100, 20.12) returns 2012.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }
}