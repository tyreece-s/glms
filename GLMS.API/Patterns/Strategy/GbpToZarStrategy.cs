namespace GLMS.API.Patterns.Strategy;

/*
GbpToZarStrategy:
-> Concrete Strategy that converts a GBP amount to ZAR (Refactoring Guru, 2014a).
-> CurrencyCode "GBP" is the dictionary key ServiceRequestService uses to resolve this strategy at runtime.
*/

public class GbpToZarStrategy : ICurrencyConversionStrategy
{
    public string CurrencyCode => "GBP";

    // Multiplies the GBP amount by the GBP-to-ZAR exchange rate.
    // -> e.g. Convert(100, 23.11) returns 2311.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }
}
