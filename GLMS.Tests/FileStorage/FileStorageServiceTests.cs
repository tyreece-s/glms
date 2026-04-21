using FluentAssertions;
using GLMS.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;

namespace GLMS.Tests.FileStorage;

// Unit tests for FileStorageService.
// -> Uses a real temp directory — no mocks needed, behaviour is pure filesystem I/O
// -> IDisposable cleans up the temp folder after every test class run
// -> Each test gets a fresh service instance pointing at an isolated temp path


public class FileStorageServiceTests : IDisposable
{
    private readonly string _tempDir; // temp dir for this test run
    private readonly FileStorageService _sut; // sut = System Under Test

    public FileStorageServiceTests()
    {
        // Create a unique temp directory for this test run
        // -> Prevents tests from interfering with each other
        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(Path.Combine(_tempDir, "uploads", "contracts"));

        // Mock IWebHostEnvironment so FileStorageService uses temp dir as WebRootPath
        var envMock = new Mock<IWebHostEnvironment>();
        envMock.Setup(e => e.WebRootPath).Returns(_tempDir);

        _sut = new FileStorageService(envMock.Object);
    }

    // Builds a fake IFormFile from raw bytes, with a given filename and content type
    private static IFormFile MakeFakeFile(string fileName, string contentType, byte[]? content = null)
    {
        var bytes = content ?? [0x25, 0x50, 0x44, 0x46, 0x2D]; // "%PDF-" magic bytes
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    // 1. Expected behaviour

    [Fact]
    public async Task SaveAsync_ValidPdf_SavesFileToDiskAndReturnsNames()
    {
        // Arrange
        var file = MakeFakeFile("agreement.pdf", "application/pdf");

        // Act
        var result = await _sut.SaveAsync(file);

        // Assert
        result.StoredFileName.Should().EndWith(".pdf");
        result.OriginalFileName.Should().Be("agreement.pdf");

        // The UUID-named file must actually exist on disk
        var fullPath = Path.Combine(_tempDir, "uploads", "contracts", result.StoredFileName);
        File.Exists(fullPath).Should().BeTrue();
    }

    // 2. Two files with the same original name should be stored with different UUID names to prevent collisions
    [Fact]
    public async Task SaveAsync_TwoFilesWithSameOriginalName_StoredAsDifferentUuids()
    {
        // Ensures UUID naming prevents collisions
        var file1 = MakeFakeFile("agreement.pdf", "application/pdf");
        var file2 = MakeFakeFile("agreement.pdf", "application/pdf");

        var result1 = await _sut.SaveAsync(file1);
        var result2 = await _sut.SaveAsync(file2);

        // Stored names must differ even though original names are identical
        result1.StoredFileName.Should().NotBe(result2.StoredFileName);

        var path1 = Path.Combine(_tempDir, "uploads", "contracts", result1.StoredFileName);
        var path2 = Path.Combine(_tempDir, "uploads", "contracts", result2.StoredFileName);
        File.Exists(path1).Should().BeTrue();
        File.Exists(path2).Should().BeTrue();
    }

    // 3. Validation guards against invalid files and malicious inputs

    [Fact]
    public async Task SaveAsync_ExeFile_ThrowsInvalidOperationException()
    {
        // .exe file disguised as .pdf should be rejected by content type check
        var file = MakeFakeFile("malware.exe", "application/octet-stream");

        var act = async () => await _sut.SaveAsync(file);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*PDF*");
    }

    // empty file should be rejected
    [Fact]
    public async Task SaveAsync_EmptyFile_ThrowsArgumentException()
    {
        var stream = new MemoryStream([]); // empty content
        var file = new FormFile(stream, 0, 0, "file", "empty.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var act = async () => await _sut.SaveAsync(file);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*empty*");
    }

    // null file should be rejected
    [Fact]
    public async Task SaveAsync_NullFile_ThrowsArgumentException()
    {
        // null input edge case
        var act = async () => await _sut.SaveAsync(null!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    // .pdf extension but wrong content type should be rejected
    [Fact]
    public async Task SaveAsync_PdfExtensionButWrongContentType_ThrowsInvalidOperationException()
    {
        // File renamed to .pdf but content type reveals its true nature
        // -> Guards against renaming attack
        var file = MakeFakeFile("notreally.pdf", "application/octet-stream");

        var act = async () => await _sut.SaveAsync(file);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*content type*");
    }

    // 4. Filename sanitisation

    [Fact]
    public async Task SaveAsync_PathTraversalFilename_SanitisedSafely()
    {
        // "../../etc/passwd.pdf" must not escape the upload directory
        var file = MakeFakeFile("../../etc/passwd.pdf", "application/pdf");

        var result = await _sut.SaveAsync(file);

        // Original name stored should not contain path separators
        result.OriginalFileName.Should().NotContain("..");
        result.OriginalFileName.Should().NotContain("/");
    }

    // long filename 
    [Fact]
    public async Task SaveAsync_FilenameLongerThan255Chars_TrimmedTo255()
    {
        var longName = new string('a', 300) + ".pdf";
        var file = MakeFakeFile(longName, "application/pdf");

        var result = await _sut.SaveAsync(file);

        result.OriginalFileName.Length.Should().BeLessThanOrEqualTo(255);
    }

    // 5. Load and Delete

    [Fact]
    public async Task LoadAsync_ExistingFile_ReturnsBytesAndOriginalName()
    {
        var file = MakeFakeFile("contract.pdf", "application/pdf");
        var saved = await _sut.SaveAsync(file);

        var loaded = await _sut.LoadAsync(saved.StoredFileName, "contract.pdf");

        loaded.Should().NotBeNull();
        loaded!.ContentType.Should().Be("application/pdf");
        loaded.OriginalFileName.Should().Be("contract.pdf");
        loaded.Content.Should().NotBeEmpty();
    }

    // non existent file
    [Fact]
    public async Task LoadAsync_NonExistentFile_ReturnsNull()
    {
        // Controller checks for null and returns 404 — no exception expected
        var result = await _sut.LoadAsync("nonexistent.pdf", "whatever.pdf");

        result.Should().BeNull();
    }

    // Delete existing file
    [Fact]
    public async Task Delete_ExistingFile_RemovesFromDisk()
    {
        var file = MakeFakeFile("todelete.pdf", "application/pdf");
        var saved = await _sut.SaveAsync(file);

        var fullPath = Path.Combine(_tempDir, "uploads", "contracts", saved.StoredFileName);
        File.Exists(fullPath).Should().BeTrue(); // confirm it's there first

        _sut.Delete(saved.StoredFileName);

        File.Exists(fullPath).Should().BeFalse();
    }

    // Delete non-existent file should not throw
    [Fact]
    public void Delete_NonExistentFile_DoesNotThrow()
    {
        // Deleting a file that doesn't exist should be a no-op, not an error
        var act = () => _sut.Delete("ghost.pdf");

        act.Should().NotThrow();
    }

    // cleanup after tests, deletes the temp directory and all files created during testing

    public void Dispose()
    {
        // Delete the temp directory and everything inside it after all tests in this class run
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}