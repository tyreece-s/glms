namespace GLMS.API.DTOs;

// This dto is used to represent the result of an authentication operation (register/login) (Rick-Anderson, n.d.)
public class AuthOperationResult
{
    public bool IsSuccess { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;

    public static AuthOperationResult Success(string token) => new()
    {
        IsSuccess = true,
        Token = token
    };

    public static AuthOperationResult Failure(string errorMessage) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage
    };
}
