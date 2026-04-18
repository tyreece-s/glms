using GLMS.Web.Patterns.Strategy;
using FluentAssertions;

namespace GLMS.Tests.Strategy;

// Unit tests for UsdToZarStrategy.
// -> No mocks needed — pure math, no external dependencies needed.
// -> Covers edge cases e.g. zero amount, zero rate, negative amount etc.
// (Fluent Assertions, 2026) (Refactoring Guru, n.d.) (Tripathi, 2024)
public class UsdToZarStrategyTests
{
    private readonly UsdToZarStrategy _strategy = new(); // class under test

    [Fact]
    // 1. Valid Amount and Rate —> Normal conversion from USD to ZAR.
    public void Convert_ValidAmountAndRate_ReturnsCorrectZarAmount()
    {
        // Arrange: 100 USD at a rate of 18.45
        var amount = 100m;
        var rate = 18.45m;

        // Act
        var result = _strategy.Convert(amount, rate);

        // Assert: 100 * 18.45 = 1845.00
        result.Should().Be(1845.00m);
    }

    [Fact]
    // 2. Edge case —> zero amount should always return zero regardless of rate.
    public void Convert_ZeroAmount_ReturnsZero()
    {
        var result = _strategy.Convert(0m, 18.45m);

        result.Should().Be(0m);
    }

    [Fact]
    // 3. Edge case —> zero rate means the currency has no value, result must be zero.
    public void Convert_ZeroRate_ReturnsZero()
    {
        var result = _strategy.Convert(100m, 0m);

        result.Should().Be(0m);
    }

    [Fact]
    // 4. Edge case —> negative amount returns a negative result.
    // -> Expected behaviour as the strategy does not validate against negatives.
    // -> That responsibility belongs to CostValidationHandler in the CoR chain (Refactoring Guru, n.d.)
    public void Convert_NegativeAmount_ReturnsNegativeResult()
    {
        var result = _strategy.Convert(-50m, 18.45m);

        // -50 * 18.45 = -922.50
        result.Should().Be(-922.50m);
    }

    [Fact]
    // 5. Edge case —> both inputs zero, result must be zero.
    public void Convert_BothZero_ReturnsZero()
    {
        var result = _strategy.Convert(0m, 0m);

        result.Should().Be(0m);
    }
}

// References:
// - Fluent Assertions. (2026). Exceptions. [online] Available at: https://fluentassertions.com/exceptions/ [Accessed 17 Apr. 2026].
// - Refactoring Guru (n.d.). Chain of Responsibility. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/chain-of-responsibility [Accessed 17 Apr. 2026].
// - Tripathi, P. (2024). Test Driven Development: Principles, Practices, and Pragmatic Implementation. [online] Medium. Available at: https://medium.com/@tripathi.pratul/test-driven-development-a27cbea53360 [Accessed 17 Apr. 2026].