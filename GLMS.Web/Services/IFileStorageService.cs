namespace GLMS.Web.Services;

/*
IFileStorageService:
-> Defines the file storage logic layer for PDF upload, download, and deletion (tdykstra, 2024b)
-> Enables mocking in tests —> no real disk access needed (Rahman, 2020).
*/

public interface IFileStorageService
{
    // Save file to disk (server)
    Task<FileStorageResult> SaveAsync(IFormFile file);

    // Load file from disk
    Task<FileDownloadResult?> LoadAsync(string storedFileName, string originalFileName);

    // Delete file from disk by stored filename (UUID)
    void Delete(string storedFileName);
}

// Result returned after a successful save operation
public record FileStorageResult(string StoredFileName, string OriginalFileName);

// Result returned when loading a file for download
public record FileDownloadResult(byte[] Content, string ContentType, string OriginalFileName);