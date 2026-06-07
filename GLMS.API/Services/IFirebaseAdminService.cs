namespace GLMS.API.Services;

// Abstraction over Firebase Auth operations so the test factory can swap in a no-op without initialising Firebase Admin.
public interface IFirebaseAdminService
{
    /* Creates a Firebase account and returns the new user's UID (Admin SDK). */
    Task<string> CreateUserAsync(string email, string password);

    /* Validates credentials via the Firebase Identity Toolkit REST API and returns the matching UID. */
    Task<string> SignInAsync(string email, string password);

    /* Permanently removes a Firebase account by UID (Admin SDK). Silently succeeds if the account is already gone. */
    Task DeleteUserAsync(string uid);
}
