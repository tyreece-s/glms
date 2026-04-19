namespace GLMS.Web.Patterns.Strategy;

// Concrete Strategy — converts a USD amount to ZAR.
// -> Implements ICurrencyConversionStrategy.
// -> CurrencyCode property allows ServiceRequestService to resolve this strategy
//    from a dictionary keyed by currency code —> no hardcoded switch needed.
// -> The rate is fetched separately by IExchangeRateProvider and passed in.
// -> This class is only responsible for the math — it never fetches rates itself.
// -> Registered as AddScoped<ICurrencyConversionStrategy, UsdToZarStrategy>() in Program.cs.
public class UsdToZarStrategy : ICurrencyConversionStrategy
{
    // Key used by the strategy dictionary in ServiceRequestService
    public string CurrencyCode => "USD";

    // Multiplies the USD amount by the USD-to-ZAR exchange rate.
    // -> e.g. Convert(100, 16.45) returns 1645.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }
}