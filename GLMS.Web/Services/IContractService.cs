using GLMS.Web.Models;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.Services;

/*
IContractService:
-> Abstracts all /api/contracts/* HTTP calls
-> File upload and download go through the API —> no local file system access in GLMS.Web
*/
public interface IContractService
{
    Task<List<Contract>> GetAllAsync();
    Task<Contract?> GetByIdAsync(int id);
    Task<Contract?> GetByIdWithClientAsync(int id);
    Task<(bool IsValid, string ErrorMessage)> AddAsync(Contract contract, IFormFile? file);
    Task<(bool IsValid, string ErrorMessage)> UpdateAsync(Contract contract, IFormFile? file);
    Task<(bool IsValid, string ErrorMessage)> DeleteAsync(int id);
    Task<bool> UpdateStatusAsync(int id, ContractStatus status);
    Task<List<Contract>> SearchAsync(ContractStatus? status, DateTime? from, DateTime? to);
    Task<(byte[] Content, string ContentType, string FileName)?> DownloadAsync(int id);
}
