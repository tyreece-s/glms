namespace GLMS.API.Patterns.Strategy;

/*
CnyToZarStrategy:
-> Concrete Strategy that converts a CNY amount to ZAR.
-> CurrencyCode "CNY" is the dictionary key ServiceRequestService uses to resolve this strategy at runtime.
*/

public class CnyToZarStrategy : ICurrencyConversionStrategy
{
    public string CurrencyCode => "CNY";

    // Multiplies the CNY amount by the CNY-to-ZAR exchange rate.
    // -> e.g. Convert(100, 2.65) returns 265.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }
}
