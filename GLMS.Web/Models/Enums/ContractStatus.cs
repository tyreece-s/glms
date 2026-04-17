namespace GLMS.Web.Models.Enums;

/* 
Enum —> 4 possible states a contract can be in.
- single source of truth for contract status 
- DB stores it, State pattern reads it, CoR chain checks it, UI displays it
*/

public enum ContractStatus
{
    Draft,
    Active,
    Expired,
    OnHold
}

// References:
// - Refactoring Guru(n.d.). State. [online] refactoring.guru.Available at: https://refactoring.guru/design-patterns/state [Accessed 17 Apr. 2026].
// - Refactoring Guru (n.d.). Chain of Responsibility. [online] refactoring.guru.Available at: https://refactoring.guru/design-patterns/chain-of-responsibility [Accessed 17 Apr. 2026].