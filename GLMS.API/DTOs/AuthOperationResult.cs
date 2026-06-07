namespace GLMS.API.DTOs;

/*
AuthOperationResult:
-> Returned by AuthService.RegisterAsync and LoginAsync (Rick-Anderson, n.d.)
-> Carries the minted JWT and user identifiers so callers can capture userId without a second profile request
*/

public class AuthOperationResult
{
    public bool IsSuccess { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;

    /* Included so Newman / MVC callers can store userId immediately after register or login */
    public int UserId { get; set; }
    public string FirebaseUuid { get; set; } = string.Empty;

    public static AuthOperationResult Success(string token, int userId = 0, string firebaseUuid = "") => new()
    {
        IsSuccess = true,
        Token = token,
        UserId = userId,
        FirebaseUuid = firebaseUuid
    };

    public static AuthOperationResult Failure(string errorMessage) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage
    };
}
