using GLMS.API.DTOs;

namespace GLMS.API.Patterns.Validation;

/*
BaseValidationHandler:
-> Abstract base that stores the next handler reference and provides pass-through logic (Refactoring Guru, n.d.).
-> Concrete handlers only implement their own validation rule — chaining is handled here (Djokic, 2024).
-> If no next handler exists, the chain ends and returns success.
*/

public abstract class BaseValidationHandler : IValidationHandler
{
    // Reference to the next handler in the chain — null means end of chain
    protected IValidationHandler? _next;

    // Stores the next handler and returns it, enabling fluent chaining if needed
    public void SetNext(IValidationHandler handler)
    {
        _next = handler;
    }

    // Passes the context to the next handler.
    // -> If no next handler exists, the chain ends and return success
    public virtual ValidationResult Handle(ValidationContext context)
    {
        if (_next is not null)
            return _next.Handle(context);

        // End of chain reached with no failures -> validation passed/ended
        return new ValidationResult { IsValid = true };
    }
}