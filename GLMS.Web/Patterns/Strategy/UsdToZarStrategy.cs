namespace GLMS.Web.Patterns.Strategy;

// Concrete Strategy — converts a USD amount to ZAR.
// -> Implements ICurrencyConversionStrategy.
// -> The rate is fetched separately by IExchangeRateProvider and passed in.
// -> This class is only responsible for the math — it never fetches rates itself.
// -> Registered as AddScoped<UsdToZarStrategy>() in Program.cs.
public class UsdToZarStrategy : ICurrencyConversionStrategy
{
    // Multiplies the USD amount by the USD-to-ZAR exchange rate.
    // -> e.g. Convert(100, 16.45) returns 1645.00
    public decimal Convert(decimal amount, decimal rate)
    {
        return amount * rate;
    }

}