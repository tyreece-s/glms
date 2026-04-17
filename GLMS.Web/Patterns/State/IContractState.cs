namespace GLMS.Web.Patterns.State;

// State pattern interface that decouples the status-driven behaviour.
// -> Contains the state-specific methods for the concrete states to implement
// -> Controllers depend on this interface, not concrete state classes,
//    so they remain unaware of which state is currently active.
// (Refactoring Guru, n.d.) (Spyros Ponaris, 2025) (Khan, 2023)

public interface IContractState
{

    // Returns true only when the contract's current state allows a new Service Request to be raised against it.
    bool CanCreateServiceRequest();

    // Returns the formatted, readable name of this state -> for validation messages, UI display etc.
    string GetStatusName();
}

// References:
// - Refactoring Guru (n.d.). State. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/state [Accessed 17 Apr. 2026].
// - Spyros Ponaris (2025). Understanding the State Pattern. [online] DEV Community. Available at: https://dev.to/stevsharp/understanding-the-state-pattern-4bf0 [Accessed 17 Apr. 2026].
// - Khan, A. (2023). Implementing State Design Pattern in ASP.NET Core Web API with 3-Tier Architecture. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/implementing-state-design-pattern-in-asp-net-core-web-api-with-3-tier-architectu/ [Accessed 17 Apr. 2026].