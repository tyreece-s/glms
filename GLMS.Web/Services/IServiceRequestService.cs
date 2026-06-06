using GLMS.Web.Models;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.Services;

/*
IServiceRequestService:
-> Abstracts all /api/servicerequests/* HTTP calls
-> Create forwards fields to the API which runs the CoR + Strategy pipeline server-side
*/
public interface IServiceRequestService
{
    Task<List<ServiceRequest>> GetAllAsync();
    Task<ServiceRequest?> GetByIdAsync(int id);
    Task<(bool IsValid, string ErrorMessage)> CreateAsync(
        int contractId, string description, decimal costAmount, string currency, IFormFile? file);
    Task<(bool IsValid, string ErrorMessage)> UpdateAsync(
        int id, string description, ServiceRequestStatus status, IFormFile? file);
    Task<(bool IsValid, string ErrorMessage)> DeleteAsync(int id);
    Task<(byte[] Content, string ContentType, string FileName)?> DownloadAsync(int id);
}
