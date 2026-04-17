using GLMS.Web.Models.Enums;

namespace GLMS.Web.Patterns.State;


// Translates the ContractStatus enum value stored in the database into the correct runtime IContractState object.
// -> Needed as EF Core stores ContractStatus as an integer column.
// -> Contract loads from the DB as an enum, not a state object.
// -> This factory bridges the gap between DB enum and runtime state object, 
// -> keeping the mapping out of controllers, services, contract model
// (Refactoring Guru, 2014a) (Reddy, 2025)

public static class ContractStateFactory
{

    // Returns the IContractState that maps the given ContractStatus enum value from db.
    // -> Converts that integer into the correct state object and assigns it to contract.State.
    // -> Throws ArgumentOutOfRangeException for any unrecognised value so new statuses are never silently ignored.
    public static IContractState Create(ContractStatus status) => status switch
    {
        // modern switch expression (BillWagner, 2022)

        ContractStatus.Draft => new DraftState(),
        ContractStatus.Active => new ActiveState(),
        ContractStatus.Expired => new ExpiredState(),
        ContractStatus.OnHold => new OnHoldState(),

        // if a new enum value is added and this factory is not updated, raise exception error
        _ => throw new ArgumentOutOfRangeException(nameof(status),
                 $"No concrete state class mapped for ContractStatus.{status}")
    };
}

// References:
// - Refactoring Guru (2014a). Factory Method. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/factory-method [Accessed 17 Apr. 2026].
// - Reddy, J.K. (2025). Using Enums as Strings in EF Core. [online] Medium. Available at: https://levelup.gitconnected.com/using-enums-as-strings-in-ef-core-37352f9bb0e8 [Accessed 17 Apr. 2026].
// - BillWagner (2022). switch expression - Evaluate a pattern match expression using the `switch` expression - C# reference. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/switch-expression [Accessed 17 Apr. 2026].
