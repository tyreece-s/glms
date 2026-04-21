using GLMS.Web.DTOs;
using GLMS.Web.Models;

namespace GLMS.Web.Patterns.Validation;

/*
ValidationContext:
-> Bundles the ServiceRequestDto and pre-loaded Contract into a single object passed through the CoR chain (Oussama Belhadi, 2025).
-> Pre-loading the Contract in the service layer means handlers never need DB access (Rahman, 2023).
-> Contract.State is set via ContractStateFactory before this context is built —
   ContractStatusHandler depends on this being populated (Emre Berk Göğer, 2025).
*/
public class ValidationContext
{
    // The incoming service request data from the controller
    public ServiceRequestDto Request { get; set; } = null!;

    // The contract loaded by the service layer
    public Contract? Contract { get; set; }
}