namespace GLMS.Web.DTOs;


/* 
Data Transfer Objects (DTOs) 
-> used to move data between layers (Rick-Anderson, n.d.)
-> not saved by EF Core to database (Rick-Anderson, n.d.)
-> this DTO is used to return validation results (i.e success/error messages) between
   the business layers and controllers e.g. ContractService returns ValidationResult to 
   ContractsController which displays business logic errors in the View (Oussama Belhadi, 2025). 
*/

public class ValidationResult
{
    public bool IsValid { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;

    // Static Factory helper methods so callers do not need to instantiate ValidationResult directly 
    // -> Cleans up CoR chain code. (Emre Berk Göğer, 2025)
    public static ValidationResult Success() => new() { IsValid = true };

    public static ValidationResult Failure(string message) => new()
    {
        IsValid = false,
        ErrorMessage = message
    };
}