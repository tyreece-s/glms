using GLMS.Web.DTOs;

namespace GLMS.Web.Patterns.Validation;

// Interface every handler in the CoR chain must implement.
// -> The CoR chain only works if every handler is interchangeable, this enforces that guarantee.
// -> SetNext() wires handlers together at runtime (in ServiceRequestService.BuildChain())
// -> Handle() either processes the context or passes it to the next handler
// -> ServiceRequestService depends on this interface, never on concrete handlers (DIP)
public interface IValidationHandler
{
    // Links this handler to the next one in the chain
    void SetNext(IValidationHandler handler);

    // Processes the context -> either returns a failure result or passes forward
    ValidationResult Handle(ValidationContext context);
}