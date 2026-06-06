using System.Text.Json;
using System.Text.Json.Serialization;
using GLMS.Web.Models;

namespace GLMS.Web.Services;

/*
ClientService:
-> HttpClient wrapper for all /api/clients/* endpoints
-> BearerTokenHandler (registered in DI) automatically attaches the JWT on every request (Microsoft, 2024)
*/
public class ClientService(HttpClient http) : IClientService
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<List<Client>> GetAllAsync()
    {
        try
        {
            return await http.GetFromJsonAsync<List<Client>>("/api/clients", _json) ?? [];
        }
        catch (HttpRequestException)
        {
            return [];
        }
    }

    public async Task<Client?> GetByIdAsync(int id)
    {
        try
        {
            var response = await http.GetAsync($"/api/clients/{id}");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<Client>(_json);
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    public async Task<Client?> GetByIdWithContractsAsync(int id)
    {
        /* API's GET /api/clients/{id} includes the Contracts collection */
        return await GetByIdAsync(id);
    }

    public async Task<string?> AddAsync(Client client)
    {
        try
        {
            var response = await http.PostAsJsonAsync(
                "/api/clients",
                new { client.Name, client.Email, client.PhoneNumber, client.Address, client.Region },
                _json);

            return response.IsSuccessStatusCode ? null : await ReadErrorAsync(response);
        }
        catch (HttpRequestException ex)
        {
            return ex.Message;
        }
    }

    public async Task<string?> UpdateAsync(int id, Client client)
    {
        try
        {
            var response = await http.PutAsJsonAsync(
                $"/api/clients/{id}",
                new { client.Name, client.Email, client.PhoneNumber, client.Address, client.Region },
                _json);

            return response.IsSuccessStatusCode ? null : await ReadErrorAsync(response);
        }
        catch (HttpRequestException ex)
        {
            return ex.Message;
        }
    }

    public async Task<(bool IsValid, string ErrorMessage)> DeleteAsync(int id)
    {
        try
        {
            var response = await http.DeleteAsync($"/api/clients/{id}");
            if (response.IsSuccessStatusCode) return (true, string.Empty);
            return (false, await ReadErrorAsync(response));
        }
        catch (HttpRequestException ex)
        {
            return (false, ex.Message);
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
