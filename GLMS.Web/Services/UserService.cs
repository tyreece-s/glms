using System.Text.Json;
using System.Text.Json.Serialization;
using GLMS.Web.Models;

namespace GLMS.Web.Services;

/*
UserService:
-> HttpClient wrapper for /api/users/* endpoints
-> Role assignment used by admin; profile read used for role-based UI redirects (JeremyLikness, 2026)
*/
public class UserService(HttpClient http) : IUserService
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<List<UserModel>> GetAllAsync()
    {
        try
        {
            return await http.GetFromJsonAsync<List<UserModel>>("/api/users", _json) ?? [];
        }
        catch (HttpRequestException)
        {
            return [];
        }
    }

    public async Task<UserModel?> GetProfileAsync()
    {
        try
        {
            var response = await http.GetAsync("/api/users/profile");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<UserModel>(_json);
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    public async Task<string?> AssignRoleAsync(int id, string role, int? clientId)
    {
        try
        {
            var response = await http.PatchAsJsonAsync(
                $"/api/users/{id}/role",
                new { Role = role, ClientId = clientId },
                _json);

            return response.IsSuccessStatusCode ? null : await ReadErrorAsync(response);
        }
        catch (HttpRequestException ex)
        {
            return ex.Message;
        }
    }

    public async Task<string?> DeleteAsync(int id)
    {
        try
        {
            var response = await http.DeleteAsync($"/api/users/{id}");
            return response.IsSuccessStatusCode ? null : await ReadErrorAsync(response);
        }
        catch (HttpRequestException ex)
        {
            return ex.Message;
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

    private record ErrorBody(string? Error);
}
