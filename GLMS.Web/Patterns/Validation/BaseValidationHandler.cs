using GLMS.Web.DTOs;

namespace GLMS.Web.Patterns.Validation;

// Abstract base that provides the chaining mechanism for all CoR handlers.
// -> Concrete handlers inherit SetNext() and the pass-through Handle() for free
// -> Subclasses override Handle(): run their check, return failure OR call base.Handle(ctx)
// -> Separates chaining plumbing (here) from validation rules (concrete handlers)
public abstract class BaseValidationHandler : IValidationHandler
{
    // Reference to the next handler in the chain — null means end of chain
    protected IValidationHandler? _next;

    // Stores the next handler and returns it, enabling fluent chaining if needed
    public void SetNext(IValidationHandler handler)
    {
        _next = handler;
    }

    // Default behaviour: pass the context to the next handler.
    // -> If no next handler exists, the chain ends and we return success
    // -> Concrete handlers call base.Handle(context) to invoke this
    public virtual ValidationResult Handle(ValidationContext context)
    {
        if (_next is not null)
            return _next.Handle(context);

        // End of chain reached with no failures -> validation passed
        return new ValidationResult { IsValid = true };
    }
}