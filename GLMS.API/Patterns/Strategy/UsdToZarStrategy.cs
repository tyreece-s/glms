namespace GLMS.API.Patterns.Strategy;

/*
UsdToZarStrategy:
-> Concrete Strategy that converts a USD amount to ZAR (Refactoring Guru, 2014a).
-> CurrencyCode "USD" is the dictionary key ServiceRequestService uses to resolve this strategy at runtime.
*/

public class UsdToZarStrategy : ICurrencyConversionStrategy
{
    public string CurrencyCode => "USD";

    // Multiplies the USD amount by the USD-to-ZAR exchange rate.
    // -> e.g. Convert(100, 16.45) returns 1645.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }
}