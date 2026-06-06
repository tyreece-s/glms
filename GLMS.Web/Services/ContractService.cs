using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.Services;

/*
ContractService:
-> HttpClient wrapper for all /api/contracts/* endpoints
-> Uses multipart/form-data for create and update to support optional PDF file upload (jongalloway, 2022)
-> Download proxies the API's FileContentResult bytes back to the MVC controller (adegeo, n.d.)
*/
public class ContractService(HttpClient http) : IContractService
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<List<Contract>> GetAllAsync()
    {
        try
        {
            return await http.GetFromJsonAsync<List<Contract>>("/api/contracts", _json) ?? [];
        }
        catch (HttpRequestException)
        {
            return [];
        }
    }

    public async Task<Contract?> GetByIdAsync(int id)
    {
        try
        {
            var response = await http.GetAsync($"/api/contracts/{id}");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<Contract>(_json);
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    public async Task<Contract?> GetByIdWithClientAsync(int id)
    {
        /* API's GET /api/contracts/{id} returns the contract with its Client included */
        return await GetByIdAsync(id);
    }

    public async Task<(bool IsValid, string ErrorMessage)> AddAsync(Contract contract, IFormFile? file)
    {
        try
        {
            using var content = BuildContractContent(contract, file);
            var response = await http.PostAsync("/api/contracts", content);
            if (response.IsSuccessStatusCode) return (true, string.Empty);
            return (false, await ReadErrorAsync(response));
        }
        catch (HttpRequestException ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool IsValid, string ErrorMessage)> UpdateAsync(Contract contract, IFormFile? file)
    {
        try
        {
            using var content = BuildContractContent(contract, file);
            var response = await http.PutAsync($"/api/contracts/{contract.Id}", content);
            if (response.IsSuccessStatusCode) return (true, string.Empty);
            return (false, await ReadErrorAsync(response));
        }
        catch (HttpRequestException ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool IsValid, string ErrorMessage)> DeleteAsync(int id)
    {
        try
        {
            var response = await http.DeleteAsync($"/api/contracts/{id}");
            if (response.IsSuccessStatusCode) return (true, string.Empty);
            return (false, await ReadErrorAsync(response));
        }
        catch (HttpRequestException ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<bool> UpdateStatusAsync(int id, ContractStatus status)
    {
        try
        {
            /* PATCH endpoint accepts { "Status": "Active" } —> API has JsonStringEnumConverter (gewarren, 2025) */
            var response = await http.PatchAsJsonAsync(
                $"/api/contracts/{id}/status",
                new { Status = status.ToString() },
                _json);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    public async Task<List<Contract>> SearchAsync(ContractStatus? status, DateTime? from, DateTime? to)
    {
        try
        {
            var query = BuildSearchQuery(status, from, to);
            return await http.GetFromJsonAsync<List<Contract>>($"/api/contracts{query}", _json) ?? [];
        }
        catch (HttpRequestException)
        {
            return [];
        }
    }

    public async Task<(byte[] Content, string ContentType, string FileName)?> DownloadAsync(int id)
    {
        try
        {
            var response = await http.GetAsync($"/api/contracts/{id}/download");
            if (!response.IsSuccessStatusCode) return null;

            var bytes = await response.Content.ReadAsByteArrayAsync();
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/pdf";
            var rawName = response.Content.Headers.ContentDisposition?.FileNameStar
                ?? response.Content.Headers.ContentDisposition?.FileName
                ?? "download.pdf";

            return (bytes, contentType, rawName.Trim('"'));
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    /* Builds multipart/form-data content for create and update calls */
    private static MultipartFormDataContent BuildContractContent(Contract contract, IFormFile? file)
    {
        var content = new MultipartFormDataContent
        {
            { new StringContent(contract.Name), "Name" },
            { new StringContent(contract.ClientId.ToString()), "ClientId" },
            { new StringContent(contract.StartDate.ToString("yyyy-MM-dd")), "StartDate" },
            { new StringContent(contract.EndDate.ToString("yyyy-MM-dd")), "EndDate" },
            { new StringContent(contract.ServiceLevel.ToString()), "ServiceLevel" },
            { new StringContent(contract.Status.ToString()), "Status" }
        };

        if (file != null && file.Length > 0)
        {
            /* Copy to MemoryStream to avoid stream-disposal issues across async boundaries */
            var ms = new MemoryStream();
            file.CopyTo(ms);
            ms.Position = 0;

            var fileContent = new ByteArrayContent(ms.ToArray());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            content.Add(fileContent, "file", file.FileName);
        }

        return content;
    }

    private static string BuildSearchQuery(ContractStatus? status, DateTime? from, DateTime? to)
    {
        var parts = new List<string>();
        if (status.HasValue) parts.Add($"status={status.Value}");
        if (from.HasValue) parts.Add($"from={from.Value:yyyy-MM-dd}");
        if (to.HasValue) parts.Add($"to={to.Value:yyyy-MM-dd}");
        return parts.Count > 0 ? "?" + string.Join("&", parts) : string.Empty;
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
