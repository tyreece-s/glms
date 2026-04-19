using GLMS.Web.Patterns.Strategy;
using FluentAssertions;

namespace GLMS.Tests.Strategy;

// Unit tests for UsdToZarStrategy.
// -> No mocks needed — pure math, no external dependencies.
// -> Covers CurrencyCode property, edge cases: zero amount, zero rate, negative amount.
// (Fluent Assertions, 2026) (Refactoring Guru, n.d.) (Tripathi, 2024)
public class UsdToZarStrategyTests
{
    private readonly UsdToZarStrategy _strategy = new();

    [Fact]
    // 1. CurrencyCode must be "USD" — dictionary resolver in ServiceRequestService keys off this
    public void CurrencyCode_IsUsd()
    {
        _strategy.CurrencyCode.Should().Be("USD");
    }

    [Fact]
    // 2. Valid Amount and Rate -> normal conversion from USD to ZAR.
    public void Convert_ValidAmountAndRate_ReturnsCorrectZarAmount()
    {
        var result = _strategy.Convert(100m, 18.45m);

        // 100 * 18.45 = 1845.00
        result.Should().Be(1845.00m);
    }

    [Fact]
    // 3. Edge case -> zero amount should always return zero regardless of rate.
    public void Convert_ZeroAmount_ReturnsZero()
    {
        _strategy.Convert(0m, 18.45m).Should().Be(0m);
    }

    [Fact]
    // 4. Edge case -> zero rate means the currency has no value, result must be zero.
    public void Convert_ZeroRate_ReturnsZero()
    {
        _strategy.Convert(100m, 0m).Should().Be(0m);
    }

    [Fact]
    // 5. Edge case -> negative amount returns a negative result.
    // -> Expected behaviour — strategy does not validate against negatives.
    // -> That responsibility belongs to CostValidationHandler in the CoR chain.
    public void Convert_NegativeAmount_ReturnsNegativeResult()
    {
        // -50 * 18.45 = -922.50
        _strategy.Convert(-50m, 18.45m).Should().Be(-922.50m);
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