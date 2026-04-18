using FluentAssertions;
using GLMS.Web.DTOs;
using GLMS.Web.Models;
using GLMS.Web.Patterns.Validation;
using Microsoft.AspNetCore.Http;

namespace GLMS.Tests.Validation;

// Unit tests for FileTypeHandler.
// -> Covers: valid PDF, .exe blocked, null file passes, wrong MIME blocked
// -> .exe and null cases
public class FileTypeHandlerTests
{
    // Builds a minimal ValidationContext with the given file attached
    private static ValidationContext MakeContext(IFormFile? file) => new()
    {
        Request = new ServiceRequestDto
        {
            CostAmount = 100,
            Currency = "USD",
            AttachedFile = file
        },
        Contract = new Contract { State = new Web.Patterns.State.ActiveState() }
    };

    // Helper to build a fake IFormFile
    private static IFormFile MakeFakeFile(string fileName, string contentType)
    {
        var bytes = new byte[] { 0x25, 0x50, 0x44, 0x46 }; // "%PDF" magic bytes
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    // 1. Valid PDF -> passes through, base returns success
    [Fact]
    public void Handle_ValidPdf_PassesThrough()
    {
        var handler = new FileTypeHandler();
        var file = MakeFakeFile("agreement.pdf", "application/pdf");

        var result = handler.Handle(MakeContext(file));

        result.IsValid.Should().BeTrue();
    }

    // 2. Null file -> optional attachment, passes straight through
    [Fact]
    public void Handle_NullFile_PassesThrough()
    {
        var handler = new FileTypeHandler();

        var result = handler.Handle(MakeContext(null));

        result.IsValid.Should().BeTrue();
    }

    // 3. .exe file -> blocked
    [Fact]
    public void Handle_ExeFile_ReturnsInvalid()
    {
        var handler = new FileTypeHandler();
        var file = MakeFakeFile("malware.exe", "application/octet-stream");

        var result = handler.Handle(MakeContext(file));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("PDF");
    }

    // 4. Valid .pdf extension but wrong MIME type -> blocked
    // -> Guards against renaming attack (e.g. malware.exe renamed to malware.pdf)
    [Fact]
    public void Handle_PdfExtensionWrongMime_ReturnsInvalid()
    {
        var handler = new FileTypeHandler();
        var file = MakeFakeFile("sneaky.pdf", "application/octet-stream");

        var result = handler.Handle(MakeContext(file));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("content type");
    }
}