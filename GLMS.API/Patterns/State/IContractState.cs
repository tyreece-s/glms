namespace GLMS.API.Patterns.State;

/* 
State Pattern:
-> Encapsulates each Contract status in its own class so behaviour automatically changes
   when status changes (Refactoring Guru, n.d.)
-> Removes the need for scattered if/else or switch statements checking contract status across the codebase (Spyros Ponaris, 2025).
*/

/* 
Contract State Interface:
-> Decouples status-driven behaviour from the Contract entity itself (Refactoring Guru, n.d.).
-> ContractService and ContractStatusHandler depend on this abstraction, 
   so neither knows which concrete state is active at runtime (Khan, 2023)
-> Concrete states (DraftState, ActiveState, ExpiredState, OnHoldState) implement
   these methods and are created by ContractStateFactory (Khan, 2023).
*/

public interface IContractState
{
    bool CanCreateServiceRequest(); // check if a service request can be created under this contract status
    string GetStatusName(); // returns the name of the status, e.g. "Draft" —> used for display purposes in views
}