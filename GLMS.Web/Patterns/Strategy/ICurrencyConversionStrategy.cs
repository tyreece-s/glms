namespace GLMS.Web.Patterns.Strategy;

// Strategy Pattern Interface defines the contract for all currency conversion algorithms.
// -> Each concrete strategy (UsdToZarStrategy, EurToZarStrategy) implements this.
// -> ServiceRequestService depends on this interface, not on any concrete strategy.
// -> Adding a new currency means adding a new class — no existing code needs to change.
// -> This satisfies the Open/Closed Principle: open for extension, closed for modification.
// (Refactoring Guru, 2014a) (Rahman, 2023)
public interface ICurrencyConversionStrategy
{
    // Currency code this strategy handles —> used as dictionary key in ServiceRequestService
    // -> e.g. "USD", "EUR", "GBP"
    string CurrencyCode { get; }

    // Applies the conversion algorithm for this strategy's currency pair.
    // -> amount: the original cost entered by the user e.g. 100.00 USD
    // -> rate: the live exchange rate from IExchangeRateProvider e.g. 16.35
    // -> returns: the converted ZAR amount e.g. 1635.00
    decimal Convert(decimal amount, decimal rate);

}

// References:
// - Rahman, J. (2023). Understanding SOLID Principles in .NET (C#): A Practical Guide with Code Examples. [online] Medium. Available at: https://medium.com/@jeslurrahman/understanding-solid-principles-in-net-c-a-practical-guide-with-code-examples-2e759010974e [Accessed 18 Apr. 2026].
// - Refactoring Guru (2014a). Design Patterns: Strategy in C#. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy/csharp/example [Accessed 18 Apr. 2026].
