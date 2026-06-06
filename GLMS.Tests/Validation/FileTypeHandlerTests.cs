using FluentAssertions;
using GLMS.API.DTOs;
using GLMS.API.Models;
using GLMS.API.Patterns.State;
using GLMS.API.Patterns.Validation;
using Microsoft.AspNetCore.Http;

namespace GLMS.Tests.Validation;

/*
FileTypeHandlerTests
-> Tests the Second Handler in the CoR Chain in isolation (Djokic, 2024)
-> This handler runs a light check on the attached file (extension and MIME type) 
   before it reaches the heavier, server level validation inside FileStorageService.
-> Attachments are optional so a null file is a valid outcome. 
*/

public class FileTypeHandlerTests
{
    // Helper which builds a minimal ValidationContext carrying the supplied optional file.
    private static ValidationContext MakeContext(IFormFile? file) => new()
    {
        Request = new ServiceRequestDto
        {
            CostAmount = 100,
            Currency = "USD",
            AttachedFile = file
        },
        Contract = new Contract { State = new ActiveState() }
    };

    // Helper which builds a fake IFormFile with the "%PDF" magic bytes as content
    private static IFormFile MakeFakeFile(string fileName, string contentType)
    {
        var bytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    // 1. A valid .pdf file with the correct MIME type passes through to the next handler.
    [Fact]
    public void Handle_ValidPdf_PassesThrough()
    {
        // Arrange: build the handler and a context with a valid PDF attached.
        var handler = new FileTypeHandler();
        var file = MakeFakeFile("agreement.pdf", "application/pdf");

        // Act: run the handler on its own.
        var result = handler.Handle(MakeContext(file));

        // Assert: a valid PDF is not blocked; no next handler is wired so base returns success.
        result.IsValid.Should().BeTrue();
    }

    // 2. A null attachment is allowed and passes through.
    [Fact]
    public void Handle_NullFile_PassesThrough()
    {
        // optional file attachment
        var handler = new FileTypeHandler();

        var result = handler.Handle(MakeContext(null));

        // No file means nothing to check, so this passes.
        result.IsValid.Should().BeTrue();
    }

    // 3. An .exe file is rejected with an error that names "PDF".
    [Fact]
    public void Handle_ExeFile_ReturnsInvalid()
    {
        // A .exe file should be blocked by handler
        var handler = new FileTypeHandler();
        var file = MakeFakeFile("malware.exe", "application/octet-stream");

        var result = handler.Handle(MakeContext(file));

        // Result is invalid and the error tells the user PDFs are the only allowed type.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("PDF");
    }

    // 4. A file with a .pdf extension but the wrong MIME type is rejected.
    [Fact]
    public void Handle_PdfExtensionWrongMime_ReturnsInvalid()
    {
        //looks like a PDF by name but diff MIME
        var handler = new FileTypeHandler();
        var file = MakeFakeFile("sneaky.pdf", "application/octet-stream");

        var result = handler.Handle(MakeContext(file));

        // Blocked at the MIME check, with an error message pointing at the content type.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("content type");
    }
}