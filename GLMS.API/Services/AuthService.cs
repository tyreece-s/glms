using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Firebase.Auth;
using GLMS.API.DTOs;
using GLMS.API.ViewModels;
using GLMS.API.Utils;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;

namespace GLMS.API.Services;

// Service for handling authentication operations (register/login) using Firebase for authentication and JWT for session management. (Google, 2019) (Nuget.org, 2024) (damienbod, 2025)

public class AuthService(IUserService users) : IAuthService
{
    private readonly IUserService _users = users;

    // Registers a new user with Firebase and creates a local user profile in the database. Returns an AuthOperationResult indicating success/failure and the JWT token if successful.
    public async Task<AuthOperationResult> RegisterAsync(AuthViewModel model)
    {
        var auth = new FirebaseAuthProvider(new FirebaseConfig(Environment.GetEnvironmentVariable("FIREBASE_API_KEY")));

        try
        {
            await auth.CreateUserWithEmailAndPasswordAsync(model.Email, model.Password); // (Nuget.org, 2024)
            var authLink = await auth.SignInWithEmailAndPasswordAsync(model.Email, model.Password);

            var user = new Models.User
            {
                Name = model.Name,
                Username = model.Username,
                Email = model.Email,
                FirebaseUuid = authLink.User.LocalId
            };

            await _users.AddAsync(user);

            var token = BuildJwtToken(user); // build JWT token for the newly registered user
            return AuthOperationResult.Success(token);
        }
        catch (FirebaseAuthException ex)
        {
            AuthLogger.Instance.LogError(ex.Message);
            var error = JsonConvert.DeserializeObject<FirebaseErrorModel>(ex.ResponseData);
            return AuthOperationResult.Failure(error?.error?.message ?? "Registration failed");
        }
    }

    // Logs in a user by validating credentials with Firebase, checking for a corresponding local user profile, and returning an AuthOperationResult with the JWT token if successful.
    public async Task<AuthOperationResult> LoginAsync(AuthViewModel model)
    {
        var auth = new FirebaseAuthProvider(new FirebaseConfig(Environment.GetEnvironmentVariable("FIREBASE_API_KEY")));

        try
        {
            var authLink = await auth.SignInWithEmailAndPasswordAsync(model.Email, model.Password); // (Nuget.org, 2024)
            var user = await _users.GetByFirebaseUuidAsync(authLink.User.LocalId);

            if (user is null)
            {
                AuthLogger.Instance.LogError($"Authenticated Firebase user missing local profile. FirebaseUuid={authLink.User.LocalId}");
                return AuthOperationResult.Failure("Invalid email or password");
            }

            var token = BuildJwtToken(user);
            return AuthOperationResult.Success(token);
        }
        catch (FirebaseAuthException ex)
        {
            AuthLogger.Instance.LogError(ex.Message);
            return AuthOperationResult.Failure("Invalid email or password");
        }
    }

    // Helper method to build a JWT token for an authenticated user. The token includes claims for the user's Firebase UUID, email, username, role, and optionally the linked ClientId. (damienbod, 2025)
    private static string BuildJwtToken(GLMS.API.Models.User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("JWT_KEY")!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.FirebaseUuid),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        /* ClientId included so controllers can scope Client-role data access without an extra DB hit */
        if (user.ClientId.HasValue)
            claims.Add(new Claim("clientId", user.ClientId.Value.ToString()));

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
