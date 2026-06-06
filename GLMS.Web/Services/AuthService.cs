using System.Text.Json;
using System.Text.Json.Serialization;
using GLMS.Web.ViewModels;

namespace GLMS.Web.Services;

/*
AuthService:
-> HttpClient wrapper for POST /api/auth/login and POST /api/auth/register
-> No Bearer header needed —> auth endpoints are [AllowAnonymous] on the API (JeremyLikness, 2026)
*/
public class AuthService(HttpClient http) : IAuthService
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<(bool IsSuccess, string? Token, string? Error)> LoginAsync(AuthViewModel model)
    {
        try
        {
            var response = await http.PostAsJsonAsync(
                "/api/auth/login",
                new { model.Email, model.Password },
                _json);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<TokenResponse>(_json);
                return (true, body?.Token, null);
            }

            return (false, null, await ReadErrorAsync(response));
        }
        catch (HttpRequestException ex)
        {
            return (false, null, ex.Message);
        }
    }

    public async Task<(bool IsSuccess, string? Token, string? Error)> RegisterAsync(AuthViewModel model)
    {
        try
        {
            var response = await http.PostAsJsonAsync(
                "/api/auth/register",
                new { model.Email, model.Password, model.Name, model.Username },
                _json);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<TokenResponse>(_json);
                return (true, body?.Token, null);
            }

            return (false, null, await ReadErrorAsync(response));
        }
        catch (HttpRequestException ex)
        {
            return (false, null, ex.Message);
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<ErrorBody>(_json);
            return body?.Error ?? response.ReasonPhrase ?? "An unexpected error occurred.";
        }
        catch
        {
            return response.ReasonPhrase ?? "An unexpected error occurred.";
        }
    }

    private record TokenResponse(string? Token);
    private record ErrorBody(string? Error);
}
