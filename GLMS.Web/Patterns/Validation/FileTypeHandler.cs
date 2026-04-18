using GLMS.Web.DTOs;

namespace GLMS.Web.Patterns.Validation;

// Second handler in the CoR chain. Validates the attached file type if one is provided.
// -> Attachment is optional: null file passes straight through to CostValidationHandler
// -> Validates both extension AND MIME type — either mismatch is a failure
// -> FileStorageService also validates, but this catches it earlier for optional service request file uploads
public class FileTypeHandler : BaseValidationHandler
{
    private const string AllowedExtension = ".pdf";
    private const string AllowedMimeType = "application/pdf";

    public override ValidationResult Handle(ValidationContext context)
    {
        var file = context.Request.AttachedFile;

        // No file attached -> attachment is optional, pass to next handler
        if (file is null)
            return base.Handle(context);

        // Check file extension (case-insensitive)
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != AllowedExtension)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Only PDF files are allowed. Received: {extension}"
            };

        // Check MIME content type — extension alone can be spoofed
        if (file.ContentType.ToLowerInvariant() != AllowedMimeType)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Invalid file content type. Expected application/pdf, received: {file.ContentType}"
            };

        // File is valid -> pass to CostValidationHandler
        return base.Handle(context);
    }
}