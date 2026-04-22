namespace GLMS.Web.Patterns.Strategy;

/*
AedToZarStrategy:
-> Concrete Strategy that converts an AED amount to ZAR.
-> CurrencyCode "AED" is the dictionary key ServiceRequestService uses to resolve this strategy at runtime.
*/

public class AedToZarStrategy : ICurrencyConversionStrategy
{
    public string CurrencyCode => "AED";

    // Multiplies the AED amount by the AED-to-ZAR exchange rate.
    // -> e.g. Convert(100, 5.09) returns 509.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }
}
