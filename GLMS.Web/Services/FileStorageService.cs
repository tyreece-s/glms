namespace GLMS.Web.Services;

// FileStorageService.cs is the concrete implementation of IFileStorageService.
// -> All file I/O for the GLMS lives here, no other class touches the filesystem.
// -> Registered in Program.cs as builder.Services.AddScoped<IFileStorageService, FileStorageService>().
// -> IWebHostEnvironment gives us the runtime path to wwwroot (tdykstra, 2025)
// -> upload folder path built once in the constructor
public class FileStorageService(IWebHostEnvironment env) : IFileStorageService
{
    private readonly string _basePath = Path.Combine(env.WebRootPath, "uploads", "contracts"); // Base path to the uploads folder, set in the constructor (../GLMS.Web/wwwroot/uploads/contracts)

    public async Task<FileStorageResult> SaveAsync(IFormFile file)
    {
        // Validations

        // -> file must not be null or empty
        if (file == null || file.Length == 0) throw new ArgumentException("No file was provided or the file is empty.");

        // -> extension must be .pdf (case-insensitive)
        // -> Path.GetExtension returns the dot, e.g. ".pdf"
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != ".pdf") throw new InvalidOperationException("Only PDF files are allowed.");

        // -> content type must also be application/pdf
        // -> Prevents renaming a .exe to .pdf to bypass the extension check
        if (!string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("File content type must be application/pdf.");

        // Sanitise original filename
        // -> strips path separators and controls characters to prevent path traversal attacks (OWASP, 2024)
        // -> e.g. "../../etc/passwd.pdf" becomes "passwd.pdf"
        var sanitised = SanitiseFileName(file.FileName);

        // Generate UUID-based stored name
        // -> Prevents filename collisions when two contracts upload "agreement.pdf"
        // -> The original name is preserved separately in the DB for download (dotnet-bot, 2026)
        var storedFileName = $"{Guid.NewGuid()}.pdf";

        // Check the upload directory exists, if not creates it (adegeo, n.d.)
        Directory.CreateDirectory(_basePath);

        // Write to disk
        var fullPath = Path.Combine(_basePath, storedFileName); // create full path e.g. ../GLMS.Web/wwwroot/uploads/contracts/a1b2c3.pdf
        await using var stream = new FileStream(fullPath, FileMode.Create); // creates new file
        await file.CopyToAsync(stream); // async write to disk (adegeo, 2023)

        return new FileStorageResult(storedFileName, sanitised); // return both the UUID name for storage and the sanitised original name for DB record and download
    }

    public async Task<FileDownloadResult?> LoadAsync(string storedFileName, string originalFileName)
    {
        var fullPath = Path.Combine(_basePath, storedFileName);

        // Return null if the file no longer exists on disk
        // -> Caller (controller) checks for null and returns 404
        if (!File.Exists(fullPath)) return null;

        var bytes = await File.ReadAllBytesAsync(fullPath); // async read from disk (adegeo, 2023)

        // Return the original filename so the browser download dialog shows the right name
        return new FileDownloadResult(bytes, "application/pdf", originalFileName);
    }

    public void Delete(string storedFileName)
    {
        var fullPath = Path.Combine(_basePath, storedFileName);

        // Only delete if the file actually exists —> no exception if it's already gone
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }

    // Helper to sanitise the original filename by stripping path components and invalid characters (OWASP, 2024) (Khan, 2025)

    private static string SanitiseFileName(string fileName)
    {
        // Strip any directory component the browser might include
        var name = Path.GetFileName(fileName);

        // Remove characters that are invalid on any OS filesystem
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c.ToString(), string.Empty);
        }

        // Trim to 255 chars —> max filename length on most filesystems
        if (name.Length > 255)
        {
            name = name[..255];
        }

        // Fallback if sanitisation produces an empty string
        return string.IsNullOrWhiteSpace(name) ? "uploaded_file.pdf" : name;
    }
}

// References:
// - tdykstra (2025). ASP.NET Core runtime environments. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/environments?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].
// - OWASP (2024). Path Traversal | OWASP. [online] owasp.org. Available at: https://owasp.org/www-community/attacks/Path_Traversal [Accessed 18 Apr. 2026].
// - Khan, A. (2025). Preventing Path Traversal and Directory Browsing Attacks in ASP.NET Core. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/preventing-path-traversal-and-directory-browsing-attacks-in-asp-net-core/ [Accessed 18 Apr. 2026].
// - dotnet-bot (2026). Guid.NewGuid Method (System). [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.guid.newguid?view=net-10.0 [Accessed 18 Apr. 2026].
// - adegeo (n.d.). File and Stream I/O - .NET. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/io/ [Accessed 18 Apr. 2026].
// - adegeo (2023). Asynchronous File I/O - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/io/asynchronous-file-i-o [Accessed 18 Apr. 2026].