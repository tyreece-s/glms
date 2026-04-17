namespace GLMS.Web.DTOs;


// DTOs (Data Transfer Objects) carry data between layers without exposing the EF entities directly. (Rick-Anderson, n.d.)

// ValidationResult DTO —> a simple data shape that every CoR handler returns (pass/fail + message)

public class ValidationResult
{
    public bool IsValid { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;

    // Static Factory helper methods so callers do not need to instantiate ValidationResult directly -> Cleans up CoR chain code. (Emre Berk Göğer, 2025)
    public static ValidationResult Success() => new() { IsValid = true };

    public static ValidationResult Failure(string message) => new()
    {
        IsValid = false,
        ErrorMessage = message
    };

}

// References:
// - Emre Berk Göğer (2025). Static Factory Methods — An Alternative to Object Creation with Constructors. [online] Medium. Available at: https://medium.com/@emrbrkg/static-factory-methods-an-alternative-to-object-creation-with-constructors-e8ea8a559eea [Accessed 17 Apr. 2026]. 
// - Rick-Anderson (n.d.). Create Data Transfer Objects (DTOs). [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/web-api/overview/data/using-web-api-with-entity-framework/part-5 [Accessed 17 Apr. 2026].