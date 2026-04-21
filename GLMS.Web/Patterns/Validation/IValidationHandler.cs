using GLMS.Web.DTOs;

namespace GLMS.Web.Patterns.Validation;

/* 
Chain of Responsibility Pattern:
-> The CoR Pattern validates a ServiceRequest through independent, ordered handlers. 
-> Each handler tests one rule and either passes the request forward or short-circuits with an error. 
-> Any handler can be added, removed, or reordered by editing Program.cs (Djokic, 2024) (Refactoring Guru, n.d.)
*/

/*
IValidationHandler:
-> Contains the methods every handler in the CoR chain must implement (Djokic, 2024)
-> SetNext() wires handlers together at runtime in ServiceRequestService.BuildChain() (Refactoring Guru, n.d.)
-> Handle() either short-circuits with a ValidationResult.Failure or passes forward to the next handler (Djokic, 2024)
*/

public interface IValidationHandler
{
    // links current handler to the next one in the chain
    void SetNext(IValidationHandler handler);

    // runs the handlers check on the context -> returns failure or passes to next handler
    ValidationResult Handle(ValidationContext context);
}