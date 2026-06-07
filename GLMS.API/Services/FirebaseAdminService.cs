using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FirebaseAdmin.Auth;

namespace GLMS.API.Services;

/*
FirebaseAdminService:
-> CreateUserAsync / DeleteUserAsync use the Firebase Admin .NET SDK (Google, 2024)
-> SignInAsync uses the Firebase Identity Toolkit REST API because the Admin SDK cannot verify passwords (Google, 2024b)
-> IHttpClientFactory is injected for safe HttpClient reuse inside a singleton (aspnet, 2025)
*/

public class FirebaseAdminService(IHttpClientFactory httpFactory) : IFirebaseAdminService
{
    private readonly IHttpClientFactory _httpFactory = httpFactory;

    private static readonly string SignInUrl =
        "https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key=";

    public async Task<string> CreateUserAsync(string email, string password)
    {
        var record = await FirebaseAuth.DefaultInstance.CreateUserAsync(new UserRecordArgs
        {
            Email = email,
            Password = password
        });
        return record.Uid;
    }

    public async Task<string> SignInAsync(string email, string password)
    {
        var apiKey = Environment.GetEnvironmentVariable("FIREBASE_API_KEY");
        var client = _httpFactory.CreateClient();

        var response = await client.PostAsJsonAsync(
            SignInUrl + apiKey,
            new { email, password, returnSecureToken = true });

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadFromJsonAsync<RestErrorResponse>();
            throw new InvalidOperationException(err?.Error?.Message ?? "INVALID_CREDENTIALS");
        }

        var result = await response.Content.ReadFromJsonAsync<SignInResponse>();
        return result!.LocalId;
    }

    public async Task DeleteUserAsync(string uid)
    {
        try
        {
            await FirebaseAuth.DefaultInstance.DeleteUserAsync(uid);
        }
        catch (FirebaseAuthException ex) when (ex.AuthErrorCode == AuthErrorCode.UserNotFound)
        {
            /* account already gone — treat as success */
        }
    }

    /* Local DTOs for Firebase Identity Toolkit REST API response parsing (Google, 2024b) */
    private sealed record SignInResponse([property: JsonPropertyName("localId")] string LocalId);
    private sealed record RestErrorResponse([property: JsonPropertyName("error")] RestErrorBody? Error);
    private sealed record RestErrorBody([property: JsonPropertyName("message")] string? Message);
}
