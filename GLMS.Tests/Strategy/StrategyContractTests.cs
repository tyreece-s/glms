using FluentAssertions;
using GLMS.API.Patterns.Strategy;

namespace GLMS.Tests.Strategy;

/*
StrategyContractTests
-> Tests the strategy pattern implementation for currency conversion (Merwan Chinta, 2024)
-> Every concrete strategy discovered by reflection and tested against the same set of rules. 
-> This means adding a new currency strategy (e.g. GbpToZarStrategy) does
   not require a new test file, the new class joins the existing test run automatically.
 */

public class StrategyContractTests
{
    // Helper which finds every concrete ICurrencyConversionStrategy in the GLMS.Web assembly
    // and yields one instance per xUnit [Theory] row (Software Engineering Stack Exchange, 2011)(IEvangelist, n.d.)
    public static IEnumerable<object[]> AllStrategies()
    {
        var assembly = typeof(ICurrencyConversionStrategy).Assembly;

        var strategyTypes = assembly
            .GetTypes()
            .Where(t => typeof(ICurrencyConversionStrategy).IsAssignableFrom(t))
            .Where(t => t is { IsClass: true, IsAbstract: false });

        foreach (var type in strategyTypes)
        {
            var instance = (ICurrencyConversionStrategy)Activator.CreateInstance(type)!;
            yield return new object[] { instance };
        }
    }

    // 1. Every registered strategy follows the same rules:
    // -> a valid three-letter ISO code, and correct multiplication including the zero edge cases.
    [Theory]
    [MemberData(nameof(AllStrategies))] // (Xunit.net, 2025a)
    public void Strategy_SatisfiesContractInvariants(ICurrencyConversionStrategy strategy)
    {
        // Arrange: xUnit has already constructed the strategy instance via MemberData.

        // Act + Assert: each invariant is a single call followed by its own check.

        // Assert: CurrencyCode must be three uppercase letters (ISO 4217 format).
        strategy.CurrencyCode.Should().MatchRegex("^[A-Z]{3}$",
            $"{strategy.GetType().Name} must expose a valid 3-letter ISO 4217 code.");

        // Assert: converting zero amount must always give zero back.
        strategy.Convert(0m, 18.45m).Should().Be(0m);

        // Assert: converting with a zero rate must always give zero back.
        strategy.Convert(100m, 0m).Should().Be(0m);

        // Assert: Convert must be plain multiplication — no rounding, no mark-up.
        strategy.Convert(123.45m, 17.8912m).Should().Be(123.45m * 17.8912m);
    }

    // 2. No two strategies share the same currency code, so the DI lookup never has duplicate keys.
    [Fact]
    public void AllStrategies_HaveUniqueCurrencyCodes()
    {
        // Collect all discovered strategies into a list.
        var strategies = AllStrategies()
            .Select(row => (ICurrencyConversionStrategy)row[0])
            .ToList();

        // Pull their currency codes.
        var codes = strategies.Select(s => s.CurrencyCode).ToList();

        // Duplicate codes would collide when ServiceRequestService builds its dictionary lookup.
        codes.Should().OnlyHaveUniqueItems(
            "duplicate CurrencyCode values would collide in the DI dictionary lookup.");
    }
}