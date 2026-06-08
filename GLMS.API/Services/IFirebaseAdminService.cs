namespace GLMS.API.Services;

/*
Abstraction over Firebase Auth operations so the test factory can swap in a no-op without initialising Firebase Admin.
-> CreateUserAsync / DeleteUserAsync delegate to the Admin SDK (Firebase, 2024)
-> SignInAsync delegates to the Identity Toolkit REST API (Firebase, n.d.) (Google, 2025)
*/
public interface IFirebaseAdminService
{
    /* Creates a Firebase account and returns the new user's UID (Firebase, 2024) */
    Task<string> CreateUserAsync(string email, string password);

    /* Validates credentials via the Identity Toolkit REST API and returns the matching UID (Firebase, n.d.) (Google, 2025) */
    Task<string> SignInAsync(string email, string password);

    /* Permanently removes a Firebase account by UID; silently succeeds if the account is already gone (Firebase, 2024) */
    Task DeleteUserAsync(string uid);
}
