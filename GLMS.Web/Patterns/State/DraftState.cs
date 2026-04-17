using GLMS.Web.Models.Enums;

namespace GLMS.Web.Patterns.State;

// {Status}State.cs -> concrete state classes that implement the IContractState interface.
// -> provide their own implementations for the state-specific methods defined in the interface.
// (Refactoring Guru, n.d.)

// Represents a contract that has been created but not yet finalised.
// -> Service requests are not permitted as the agreement is not in effect.

public class DraftState : IContractState
{
    public bool CanCreateServiceRequest() => false;

    public string GetStatusName() => ContractStatus.Draft.ToString(); // convert enum name to string
}

// References:
// - Refactoring Guru (n.d.). State. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/state [Accessed 17 Apr. 2026].