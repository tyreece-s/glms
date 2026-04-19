using GLMS.Web.Patterns.Strategy;
using FluentAssertions;

namespace GLMS.Tests.Strategy;

// Unit tests for EurToZarStrategy.
// -> Mirrors UsdToZarStrategyTests — same edge case coverage for a different strategy.
// -> Both strategies independently tested to demonstrate the pattern fully.
// -> CurrencyCode test added — verifies dictionary resolver key is correct.
// (Fluent Assertions, 2026) (Refactoring Guru, n.d.) (Tripathi, 2024)
public class EurToZarStrategyTests
{
    private readonly EurToZarStrategy _strategy = new();

    [Fact]
    // 1. CurrencyCode must be "EUR" — dictionary resolver in ServiceRequestService keys off this
    public void CurrencyCode_IsEur()
    {
        _strategy.CurrencyCode.Should().Be("EUR");
    }

    [Fact]
    // 2. Valid Amount and Rate -> normal conversion from EUR to ZAR.
    public void Convert_ValidAmountAndRate_ReturnsCorrectZarAmount()
    {
        var result = _strategy.Convert(100m, 20.12m);

        // 100 * 20.12 = 2012.00
        result.Should().Be(2012.00m);
    }

    [Fact]
    // 3. Edge case -> zero amount returns zero.
    public void Convert_ZeroAmount_ReturnsZero()
    {
        _strategy.Convert(0m, 20.12m).Should().Be(0m);
    }

    [Fact]
    // 4. Edge case -> zero rate returns zero.
    public void Convert_ZeroRate_ReturnsZero()
    {
        _strategy.Convert(100m, 0m).Should().Be(0m);
    }

    [Fact]
    // 5. Edge case -> negative amount returns negative result.
    // -> Expected behaviour — strategy does not validate against negatives.
    // -> That responsibility belongs to CostValidationHandler in the CoR chain.
    public void Convert_NegativeAmount_ReturnsNegativeResult()
    {
        // -50 * 20.12 = -1006.00
        _strategy.Convert(-50m, 20.12m).Should().Be(-1006.00m);
    }

    [Fact]
    // 6. Edge case -> both inputs zero, result must be zero.
    public void Convert_BothZero_ReturnsZero()
    {
        _strategy.Convert(0m, 0m).Should().Be(0m);
    }
}

// References:
// - Fluent Assertions. (2026). Exceptions. [online] Available at: https://fluentassertions.com/exceptions/ [Accessed 17 Apr. 2026].
// - Refactoring Guru (n.d.). Chain of Responsibility. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/chain-of-responsibility [Accessed 17 Apr. 2026].
// - Tripathi, P. (2024). Test Driven Development: Principles, Practices, and Pragmatic Implementation. [online] Medium. Available at: https://medium.com/@tripathi.pratul/test-driven-development-a27cbea53360 [Accessed 17 Apr. 2026].