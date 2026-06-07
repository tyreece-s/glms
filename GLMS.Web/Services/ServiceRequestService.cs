using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.Services;

/*
ServiceRequestService:
-> HttpClient wrapper for all /api/servicerequests/* endpoints
-> Create and Update use multipart/form-data to carry the optional PDF attachment (jongalloway, 2022)
*/
public class ServiceRequestService(HttpClient http) : IServiceRequestService
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<List<ServiceRequest>> GetAllAsync()
    {
        try
        {
            return await http.GetFromJsonAsync<List<ServiceRequest>>("/api/servicerequests", _json) ?? [];
        }
        catch (HttpRequestException)
        {
            return [];
        }
    }

    public async Task<ServiceRequest?> GetByIdAsync(int id)
    {
        try
        {
            var response = await http.GetAsync($"/api/servicerequests/{id}");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<ServiceRequest>(_json);
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    public async Task<(bool IsValid, string ErrorMessage)> CreateAsync(
        int contractId, string description, decimal costAmount, string currency, IFormFile? file)
    {
        try
        {
            using var content = new MultipartFormDataContent
            {
                { new StringContent(contractId.ToString()), "ContractId" },
                { new StringContent(description), "Description" },
                { new StringContent(costAmount.ToString("G")), "CostAmount" },
                { new StringContent(currency), "Currency" }
            };

            AppendFile(content, file);

            var response = await http.PostAsync("/api/servicerequests", content);
            if (response.IsSuccessStatusCode) return (true, string.Empty);
            return (false, await ReadErrorAsync(response));
        }
        catch (HttpRequestException ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool IsValid, string ErrorMessage)> UpdateAsync(
        int id, string description, ServiceRequestStatus status, IFormFile? file)
    {
        try
        {
            using var content = new MultipartFormDataContent
            {
                { new StringContent(description), "Description" },
                { new StringContent(status.ToString()), "Status" }
            };

            AppendFile(content, file);

            var response = await http.PutAsync($"/api/servicerequests/{id}", content);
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
            var response = await http.DeleteAsync($"/api/servicerequests/{id}");
            if (response.IsSuccessStatusCode) return (true, string.Empty);
            return (false, await ReadErrorAsync(response));
        }
        catch (HttpRequestException ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(byte[] Content, string ContentType, string FileName)?> DownloadAsync(int id)
    {
        try
        {
            var response = await http.GetAsync($"/api/servicerequests/{id}/download");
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

    /* Copies file into a MemoryStream to avoid stream-disposal issues across async boundaries */
    private static void AppendFile(MultipartFormDataContent content, IFormFile? file)
    {
        if (file is null || file.Length == 0) return;

        var ms = new MemoryStream();
        file.CopyTo(ms);
        ms.Position = 0;

        var fileContent = new ByteArrayContent(ms.ToArray());
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
        content.Add(fileContent, "AttachedFile", file.FileName);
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
