using GLMS.Web.Models.Enums;

namespace GLMS.Web.Patterns.State;

/*
ContractStateFactory:
-> Static Factory Method which maps the ContractStatus enum stored in the DB into the correct concrete runtime IContractState object (Refactoring Guru, 2014a) (Softinbit, 2023)
-> Needed because EF Core saves ContractStatus as an integer column -Contract loads from DB as an enum, not a state object (Reddy, 2025).
*/

public static class ContractStateFactory
{

    // Maps ContractStatus enum to concrete IContractState.
    // -> ArgumentOutOfRangeException ensures new enum values are never ignored without error
    public static IContractState Create(ContractStatus status) => status switch
    {
        // Cases for each ContractStatus enum value (BillWagner, 2022)

        ContractStatus.Draft => new DraftState(),
        ContractStatus.Active => new ActiveState(),
        ContractStatus.Expired => new ExpiredState(),
        ContractStatus.OnHold => new OnHoldState(),

        // if a new enum value is added and this factory is not updated, raise exception error
        _ => throw new ArgumentOutOfRangeException(nameof(status), $"No concrete state class mapped for ContractStatus.{status}")
    };
}