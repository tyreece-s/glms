using GLMS.API.DTOs;

namespace GLMS.API.Patterns.Validation;

/*
CostValidationHandler:
-> Third and final handler in the CoR chain — validates that the service request cost is greater than zero (Refactoring Guru, n.d.).
-> Rejects zero and negative values — a service request must have a real billable cost.
-> On success, base.Handle() finds no next handler and returns ValidationResult.Success(),
   completing the chain (Oussama Belhadi, 2025).
*/

public class CostValidationHandler : BaseValidationHandler
{
    public override ValidationResult Handle(ValidationContext context)
    {
        // 1 -> cost must be greater than zero
        if (context.Request.CostAmount <= 0)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Cost must be greater than zero."
            };

        return base.Handle(context); // no next handler -> chain ends with success
    }
}