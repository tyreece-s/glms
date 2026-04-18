namespace GLMS.Web.Services;

// IFileStorageService.cs defines the interface for all file storage operations in the GLMS.
// -> Implemented by FileStorageService.
// -> Injected into ContractService (save/delete) and ContractsController (download)
// -> Tests can mock it, as controllers and services depend on the interface, not the concrete implementation (Round The Code, 2024)
// (tdykstra, 2024)

public interface IFileStorageService
{
    // Validates the file (PDF only, non-empty).
    // -> saves it to disk with a unique UUID name.
    // -> sanitises the original filename.
    // -> returns both names to the caller.
    Task<FileStorageResult> SaveAsync(IFormFile file);

    // Reads the file from disk by its stored UUID name.
    // -> returns null if the file does not exist on disk (not an exception, callers check for null).
    // -> OriginalFileName is passed in from the DB record so the download has the right name.
    Task<FileDownloadResult?> LoadAsync(string storedFileName, string originalFileName);

    // Deletes the file from disk by its stored UUID name.
    // -> Called when a Contract is deletedcto clean up the associated PDF.
    void Delete(string storedFileName);
}


// Result returned after a successful save operation
// -> StoredFileName: the UUID-based name written to disk (e.g. "a1b2c3.pdf")
// -> OriginalFileName: the sanitised version of what the user uploaded
public record FileStorageResult(string StoredFileName, string OriginalFileName);

// Result returned when loading a file for download
// -> Content: the raw bytes to stream back to the browser
// -> ContentType: always "application/pdf" for our use case
// -> OriginalFileName: restored from DB so the browser shows the user's original name
public record FileDownloadResult(byte[] Content, string ContentType, string OriginalFileName);

// References:
// - tdykstra (2024). Upload files in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].