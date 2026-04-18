namespace GLMS.Web.Patterns.Strategy;

// Concrete Strategy — converts a EUR amount to ZAR.
// -> Implements ICurrencyConversionStrategy.
// -> The rate is fetched separately by IExchangeRateProvider and passed in.
// -> This class is only responsible for the math — it never fetches rates itself.
// -> Registered as AddScoped<EurToZarStrategy>() in Program.cs.
public class EurToZarStrategy : ICurrencyConversionStrategy
{
    // Multiplies the EUR amount by the EUR-to-ZAR exchange rate.
    // -> e.g. Convert(100, 20.12) returns 2012.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }

}