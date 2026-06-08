using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FirebaseAdmin.Auth;
using GLMS.API.DTOs;
using GLMS.API.ViewModels;
using GLMS.API.Utils;
using Microsoft.IdentityModel.Tokens;

namespace GLMS.API.Services;

// Service for handling authentication operations (register/login) using Firebase for authentication and JWT for session management. (Google, 2019) (Firebase, 2024) (damienbod, 2025)

public class AuthService(IUserService users, IFirebaseAdminService firebase) : IAuthService
{
    private readonly IUserService _users = users;
    private readonly IFirebaseAdminService _firebase = firebase;

    // Registers a new user via the Firebase Admin SDK, then creates a local profile and returns a signed JWT.
    public async Task<AuthOperationResult> RegisterAsync(AuthViewModel model)
    {
        try
        {
            var uid = await _firebase.CreateUserAsync(model.Email, model.Password);

            var user = new Models.User
            {
                Name = model.Name,
                Username = model.Username,
                Email = model.Email,
                FirebaseUuid = uid
            };

            await _users.AddAsync(user);
            var token = BuildJwtToken(user);
            return AuthOperationResult.Success(token, user.Id, user.FirebaseUuid);
        }
        catch (FirebaseAuthException ex)
        {
            AuthLogger.Instance.LogError(ex.Message);
            return AuthOperationResult.Failure(ex.AuthErrorCode?.ToString() ?? "Registration failed");
        }
        catch (Exception ex)
        {
            AuthLogger.Instance.LogError(ex.Message);
            return AuthOperationResult.Failure("Registration failed");
        }
    }

    // Validates credentials via the Firebase REST API, resolves the local profile, and returns a signed JWT.
    public async Task<AuthOperationResult> LoginAsync(AuthViewModel model)
    {
        try
        {
            var uid = await _firebase.SignInAsync(model.Email, model.Password);
            var user = await _users.GetByFirebaseUuidAsync(uid);

            if (user is null)
            {
                AuthLogger.Instance.LogError($"Authenticated Firebase user missing local profile. FirebaseUuid={uid}");
                return AuthOperationResult.Failure("Invalid email or password");
            }

            var token = BuildJwtToken(user);
            return AuthOperationResult.Success(token, user.Id, user.FirebaseUuid);
        }
        catch (Exception ex)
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
