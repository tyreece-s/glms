using GLMS.Web.DTOs;

namespace GLMS.Web.Patterns.Validation;

// First handler in the CoR chain. Guards all downstream handlers.
// -> Checks contract exists, state is resolved, and state permits service request creation
// -> Cross-pattern wiring: calls IContractState.CanCreateServiceRequest() (State Pattern)
// -> Short-circuits the chain on any failure — file and cost handlers never run if this fails
public class ContractStatusHandler : BaseValidationHandler
{
    public override ValidationResult Handle(ValidationContext context)
    {
        // Guard: contract must have been loaded by the service layer
        if (context.Contract is null)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Contract not found."
            };

        // Guard: state must have been resolved via ContractStateFactory before chain runs
        if (context.Contract.State is null)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Contract state could not be resolved."
            };

        // Core business rule: delegate the decision to the State Pattern
        // -> ActiveState returns true, all others return false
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