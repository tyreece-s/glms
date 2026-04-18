using GLMS.Web.DTOs;
using GLMS.Web.Models;

namespace GLMS.Web.Patterns.Validation;

// DTO that carries everything the CoR chain needs to make validation decisions.
// -> Decouples handlers from the repository layer (no DB access in handlers)
// -> Service layer pre-loads the contract and sets contract.State before passing this in
// -> Follows Single Responsibility: handlers receive data, they don't fetch it

public class ValidationContext
{
    // The incoming service request data from the controller
    public ServiceRequestDto Request { get; set; } = null!;

    // The contract loaded by the service layer, with State already set via ContractStateFactory
    // -> Nullable: ContractStatusHandler explicitly handles the null case
    public Contract? Contract { get; set; }
}