namespace GLMS.Web.Patterns.Strategy;

// Concrete Strategy — converts a EUR amount to ZAR.
// -> Implements ICurrencyConversionStrategy.
// -> CurrencyCode property allows ServiceRequestService to resolve this strategy
//    from a dictionary keyed by currency code — no hardcoded switch needed.
// -> The rate is fetched separately by IExchangeRateProvider and passed in.
// -> This class is only responsible for the math — it never fetches rates itself.
// -> Registered as AddScoped<ICurrencyConversionStrategy, EurToZarStrategy>() in Program.cs.
public class EurToZarStrategy : ICurrencyConversionStrategy
{
    // Key used by the strategy dictionary in ServiceRequestService
    public string CurrencyCode => "EUR";

    // Multiplies the EUR amount by the EUR-to-ZAR exchange rate.
    // -> e.g. Convert(100, 20.12) returns 2012.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }
}