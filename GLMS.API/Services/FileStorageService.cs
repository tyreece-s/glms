namespace GLMS.API.Services;

/*
FileStorageService:
-> Concrete implementation of IFileStorageService — all file I/O lives here (adegeo, n.d.)
-> IWebHostEnvironment injected via primary constructor to resolve the runtime wwwroot path (tdykstra, 2025a)
-> Upload folder path built once in the constructor
*/

public class FileStorageService(IWebHostEnvironment env) : IFileStorageService
{
    // Base path to the uploads folder — ContentRootPath used because Web API has no wwwroot (adegeo, n.d.)
    private readonly string _basePath = Path.Combine(env.ContentRootPath, "uploads", "contracts");
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB (Raza Sherazi, 2024)
    private static readonly byte[] PdfSignature = [0x25, 0x50, 0x44, 0x46, 0x2D]; // %PDF- magic bytes (rik, 2011)

    // Save file to disk (server)
    public async Task<FileStorageResult> SaveAsync(IFormFile file)
    {

        // 1. file must not be null or empty
        if (file == null || file.Length == 0) throw new ArgumentException("No file was provided or the file is empty.");

        // 2. file must not exceed max size (5 MB)
        if (file.Length > MaxFileSizeBytes) throw new InvalidOperationException("File size cannot exceed 5 MB.");

        // 3. extension must be .pdf
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != ".pdf") throw new InvalidOperationException("Only PDF files are allowed.");

        // 4. content type must be application/pdf
        if (!string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("File content type must be application/pdf.");

        // 5. verify file bytes start with real PDF signature (%PDF-)
        if (!await HasPdfSignatureAsync(file)) throw new InvalidOperationException("Uploaded file content is not a valid PDF.");

        // 6. sanitise the original filename
        var sanitised = SanitiseFileName(file.FileName);

        // Generate UUID-based stored name, prevents filename collisions (dotnet-bot, 2026a)
        var storedFileName = $"{Guid.NewGuid()}.pdf";

        // 6. Check the upload directory exists, if not creates it (adegeo, n.d.)
        Directory.CreateDirectory(_basePath);

        // 7. Write to disk
        var fullPath = Path.Combine(_basePath, storedFileName); // create full path e.g. {ContentRoot}/uploads/contracts/a1b2c3.pdf
        await using var stream = new FileStream(fullPath, FileMode.Create); // creates new file
        await file.CopyToAsync(stream); // async write to disk (adegeo, 2023)

        return new FileStorageResult(storedFileName, sanitised); // return both the UUID name for storage and the sanitised original name for DB record and download
    }

    // Load file from disk for download
    public async Task<FileDownloadResult?> LoadAsync(string storedFileName, string originalFileName)
    {
        var fullPath = Path.Combine(_basePath, storedFileName); // create full path

        if (!File.Exists(fullPath)) return null;

        var bytes = await File.ReadAllBytesAsync(fullPath); // read from disk

        // Return the file content, content type, and original filename for download
        return new FileDownloadResult(bytes, "application/pdf", originalFileName);
    }

    // Delete file from disk by stored filename (UUID)
    public void Delete(string storedFileName)
    {
        var fullPath = Path.Combine(_basePath, storedFileName); // create full path

        // only delete if file exists
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }

    // Helper to sanitise the original filename by stripping path components and invalid characters (OWASP, 2024) (Khan, 2025)
    private static string SanitiseFileName(string fileName)
    {
        var name = Path.GetFileName(fileName); // get pathname

        // Remove invalid filename characters (Khan, 2025)
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c.ToString(), string.Empty);
        }

        // trim to max length (255 chars) to prevent issues with very long names (alvinashcraft, n.d.)
        if (name.Length > 255)
        {
            name = name[..255];
        }

        // if the name is empty or whitespace after sanitisation -> invalid
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Original file name is invalid after sanitisation.");

        return name;
    }

    // Helper to check if the file content starts with the PDF signature bytes (Hussien, 2025)
    private static async Task<bool> HasPdfSignatureAsync(IFormFile file)
    {
        await using var stream = file.OpenReadStream(); // open file stream for reading (adegeo, 2023)

        // check if the file is large enough to contain the PDF signature
        if (stream.Length < PdfSignature.Length)
            return false;

        // read the first few bytes and compare to the PDF signature (Hussien, 2025)
        var header = new byte[PdfSignature.Length];
        var bytesRead = await stream.ReadAsync(header, 0, header.Length);
        if (bytesRead != PdfSignature.Length)
            return false;

        // compare byte by byte
        for (int i = 0; i < PdfSignature.Length; i++)
        {
            if (header[i] != PdfSignature[i])
                return false;
        }
        return true;
    }
}