using GLMS.Web.Patterns.Strategy;
using FluentAssertions;

namespace GLMS.Tests.Strategy;

// Unit tests for EurToZarStrategy.
// -> Mirrors UsdToZarStrategyTests — same edge case coverage for a different strategy.
// -> Both strategies independently tested to demonstrate the pattern fully.
// (Fluent Assertions, 2026) (Refactoring Guru, n.d.) (Tripathi, 2024)
public class EurToZarStrategyTests
{
    private readonly EurToZarStrategy _strategy = new();

    [Fact]
    // 1. Valid Amount and Rate —> Normal conversion from EUR to ZAR.
    public void Convert_ValidAmountAndRate_ReturnsCorrectZarAmount()
    {
        // Arrange: 100 EUR at a rate of 20.12
        var amount = 100m;
        var rate = 20.12m;

        // Act
        var result = _strategy.Convert(amount, rate);

        // Assert: 100 * 20.12 = 2012.00
        result.Should().Be(2012.00m);
    }

    [Fact]
    // 2. Edge case —> zero amount returns zero.
    public void Convert_ZeroAmount_ReturnsZero()
    {
        var result = _strategy.Convert(0m, 20.12m);

        result.Should().Be(0m);
    }

    [Fact]
    // 3. Edge case —> zero rate returns zero.
    public void Convert_ZeroRate_ReturnsZero()
    {
        var result = _strategy.Convert(100m, 0m);

        result.Should().Be(0m);
    }

    [Fact]
    // 4. Edge case —> negative amount returns negative result.
    public void Convert_NegativeAmount_ReturnsNegativeResult()
    {
        var result = _strategy.Convert(-50m, 20.12m);

        // -50 * 20.12 = -1006.00
        result.Should().Be(-1006.00m);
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