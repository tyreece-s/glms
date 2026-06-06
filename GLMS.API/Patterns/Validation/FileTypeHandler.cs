using GLMS.API.DTOs;

namespace GLMS.API.Patterns.Validation;

/*
FileTypeHandler:
-> Second handler in the CoR chain — validates the attached file if one is provided (Refactoring Guru, n.d.).
-> Attachment is optional - a null file passes straight through to CostValidationHandler.
-> Validates file size, extension, and MIME type to catch common problems early with clean
   error messages before any disk I/O occurs in FileStorageService (Oussama Belhadi, 2025) (adegeo, n.d.).
*/

public class FileTypeHandler : BaseValidationHandler
{
    private const string AllowedExtension = ".pdf"; // only allow PDF files
    private const string AllowedMimeType = "application/pdf"; // standard MIME type for PDFs
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    public override ValidationResult Handle(ValidationContext context)
    {
        var file = context.Request.AttachedFile; // optional file from the request DTO

        if (file is null)
            return base.Handle(context); // no file attached, skip validation and pass to next handler

        // 1 -> file must not be empty
        if (file.Length == 0)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "The uploaded file is empty."
            };
        // 2 -> file must not exceed max size (5 MB)
        if (file.Length > MaxFileSizeBytes)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"File size cannot exceed 5 MB. Uploaded file is {file.Length / (1024.0 * 1024.0):N1} MB."
            };
        // 3 -> extension must be .pdf
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != AllowedExtension)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Only PDF files are allowed. Received: {extension}"
            };
        // 4 -> content type must be application/pdf
        if (!string.Equals(file.ContentType, AllowedMimeType, StringComparison.OrdinalIgnoreCase))
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Invalid file content type. Expected application/pdf, received: {file.ContentType}"
            };

        return base.Handle(context); // file is valid, pass to the next handler in the chain
    }
}