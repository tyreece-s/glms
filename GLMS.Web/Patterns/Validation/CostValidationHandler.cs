using GLMS.Web.DTOs;

namespace GLMS.Web.Patterns.Validation;

// Third and final handler in the CoR chain. Validates the service request cost.
// -> Rejects zero and negative values — a service request must have a real cost
// -> If cost is valid, base.Handle() finds _next is null and returns IsValid = true
// -> Validation lives here, never in the controller (C3 rubric requirement)
public class CostValidationHandler : BaseValidationHandler
{
    public override ValidationResult Handle(ValidationContext context)
    {
        // Cost must be a positive non-zero amount
        if (context.Request.CostAmount <= 0)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Cost must be greater than zero."
            };

        // Valid — end of chain, base.Handle() returns success (IsValid = true)
        return base.Handle(context);
    }
}