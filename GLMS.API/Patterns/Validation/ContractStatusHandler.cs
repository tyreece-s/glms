using GLMS.API.DTOs;

namespace GLMS.API.Patterns.Validation;

/*
ContractStatusHandler:
-> First handler in the CoR chain — guards next handlers (Refactoring Guru, n.d.).
-> Uses the State Pattern to delegate the status decision to IContractState.CanCreateServiceRequest()
   rather than checking the enum directly (Khan, 2023).
-> Ends here with a failure if the Contract is null, State is unresolved, or status does not permit creation (Oussama Belhadi, 2025).
-> If all checks pass, forwards to the next handler via base.Handle(context) (Oussama Belhadi, 2025).
*/

public class ContractStatusHandler : BaseValidationHandler
{
    public override ValidationResult Handle(ValidationContext context)
    {
        // 1 -> contract must have been loaded by the service layer
        if (context.Contract is null)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Contract not found."
            };

        // 2 -> state must have been established via ContractStateFactory before chain runs
        if (context.Contract.State is null)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Contract state could not be resolved."
            };

        // 3 -> delegate the decision to the State Pattern - Active state returns true, others return false
        if (!context.Contract.State.CanCreateServiceRequest())
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Cannot create service request — contract is {context.Contract.State.GetStatusName()}."
            };

        // Contract is valid -> pass to the next handler in the chain
        return base.Handle(context);
    }
}