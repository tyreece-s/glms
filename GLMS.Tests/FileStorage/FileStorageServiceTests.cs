using FluentAssertions;
using GLMS.API.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;

namespace GLMS.Tests.FileStorage;

/*
xUnit — the test framework (Xunit.net, 2025a)
 -> [Fact] is a single test case. 
 -> [Theory] is a data-driven test that runs once per set of [InlineData] values provided.

FluentAssertions provides readable assertions (Smith, 2024)
 -> Makes assertions read like English. 
 -> Instead of Assert.Equal(1850, result), tests here say result.Should().Be(1850). 
 -> The failure messages are also clearer when something breaks.

Moq (Gal Ilinetsky, 2022)
-> Allows us to create mock objects that implement interfaces or abstract classes.
-> Real dependencies such as a database, an HTTP client, or a file system are replaced with Moq objects
   that pretend to be those dependencies. 
-> The test controls what the mock returns and then checks whether the unit under test called it correctly.

Test-Driven Development (Tripathi, 2024)
-> TDD is the practice of writing the test before the code. 
-> The cycle is: write a failing test, write just enough code to make it pass, then clean the code up. 

The AAA pattern — Arrange, Act, Assert (Kayal, n.d.)
-> Every test in this project follows three steps:
   - Arrange: set up the objects and mocks the test needs.
   - Act: call the one method under test.
   - Assert: check the result matches what was expected.
*/


/*
FileStorageServiceTests — File Storage Service Unit Tests
-> Tests the concrete FileStorageService against a real temporary directory
-> IWebHostEnvironment is mocked to point at that temp path. 
-> Covers upload, download, and delete behaviour. 
-> Every file is saved under a unique UUID name and validated three ways: 
   by extension, by MIME type, and by reading the first bytes of the file to confirm 
   they match the PDF magic bytes.
-> The temp directory is cleaned up when each test class instance disposes.
*/

public class FileStorageServiceTests : IDisposable
{
    private const int MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private readonly string _tempDir; // temp dir created for each test class instance, deleted in Dispose() to ensure clean state for every test run

    private readonly FileStorageService _sut; // system under test

    public FileStorageServiceTests()
    {
        // Create a unique temp dir for each test class instance
        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(Path.Combine(_tempDir, "uploads", "contracts"));

        // Mock IWebHostEnvironment so the service writes into the temp directory instead of wwwroot (wadepickett, 2025) (Round The Code, 2024).
        var envMock = new Mock<IWebHostEnvironment>();
        envMock.Setup(e => e.ContentRootPath).Returns(_tempDir);

        _sut = new FileStorageService(envMock.Object);
    }

    // Helper to create a fake IFormFile with specified name, content type, and byte content (adegeo, 2023)
    private static IFormFile MakeFakeFile(string fileName, string contentType, byte[]? content = null)
    {
        var bytes = content ?? [0x25, 0x50, 0x44, 0x46, 0x2D]; // default to valid PDF magic bytes if no content provided (rik, 2011)
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    // TESTS

    // 1. A valid PDF saves to disk and the service returns the stored UUID filename and the original filename.
    [Fact]
    public async Task SaveAsync_ValidPdf_SavesFileToDiskAndReturnsNames()
    {
        // Arrange: build a fake PDF with valid magic bytes and a real filename.
        var file = MakeFakeFile("agreement.pdf", "application/pdf");

        // Act: save the file through the service under test.
        var result = await _sut.SaveAsync(file);

        // Assert: stored name is a UUID with .pdf, and the original name is preserved.
        result.StoredFileName.Should().EndWith(".pdf");
        result.OriginalFileName.Should().Be("agreement.pdf");

        // Assert: the bytes actually saved on disk under the UUID name.
        var fullPath = Path.Combine(_tempDir, "uploads", "contracts", result.StoredFileName);
        File.Exists(fullPath).Should().BeTrue();
    }

    // 2. Two uploads with the same filename produce different stored names so neither is overwritten.
    [Fact]
    public async Task SaveAsync_TwoFilesWithSameOriginalName_StoredAsDifferentUuids()
    {
        // Two separate fake files that share the same original filename.
        var file1 = MakeFakeFile("agreement.pdf", "application/pdf");
        var file2 = MakeFakeFile("agreement.pdf", "application/pdf");

        // Save both through the service one after the other.
        var result1 = await _sut.SaveAsync(file1);
        var result2 = await _sut.SaveAsync(file2);

        // The UUID stored names must differ so neither upload overwrites the other.
        result1.StoredFileName.Should().NotBe(result2.StoredFileName);

        // Both files end up on disk with their own unique names.
        var path1 = Path.Combine(_tempDir, "uploads", "contracts", result1.StoredFileName);
        var path2 = Path.Combine(_tempDir, "uploads", "contracts", result2.StoredFileName);
        File.Exists(path1).Should().BeTrue();
        File.Exists(path2).Should().BeTrue();
    }

    // 3. An .exe file is rejected before any disk write happens.
    [Fact]
    public async Task SaveAsync_ExeFile_ThrowsInvalidOperationException()
    {
        // A non .pdf extension should fail the very first check.
        var file = MakeFakeFile("malware.exe", "application/octet-stream");

        // attempt save and capture the exception
        var act = async () => await _sut.SaveAsync(file);

        // should throw error not allowing non .pdf file extensions
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // 4. An empty file (zero bytes) is rejected.
    [Fact]
    public async Task SaveAsync_EmptyFile_ThrowsArgumentException()
    {
        // Build a zero-byte form file
        var stream = new MemoryStream([]);
        var file = new FormFile(stream, 0, 0, "file", "empty.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var act = async () => await _sut.SaveAsync(file);

        // Empty files are not valid PDFs and must be rejected before any disk write.
        await act.Should().ThrowAsync<ArgumentException>();
    }

    // 5. A file larger than the 5 MB limit is rejected.
    [Fact]
    public async Task SaveAsync_FileLargerThan5Mb_ThrowsInvalidOperationException()
    {
        // Build a byte buffer one byte over the limit, with the PDF magic bytes at the front.
        var bytes = new byte[MaxFileSizeBytes + 1];
        bytes[0] = 0x25; bytes[1] = 0x50; bytes[2] = 0x44; bytes[3] = 0x46; bytes[4] = 0x2D;

        var file = MakeFakeFile("too-large.pdf", "application/pdf", bytes);

        var act = async () => await _sut.SaveAsync(file);

        // larger files are not accepted and the exception should throw
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // 6. A file exactly 5 MB in size passes the size check.
    [Fact]
    public async Task SaveAsync_Exactly5Mb_AllowsUpload()
    {
        // Exactly the max size buffer with valid PDF magic bytes at the front.
        var bytes = new byte[MaxFileSizeBytes];
        bytes[0] = 0x25; bytes[1] = 0x50; bytes[2] = 0x44; bytes[3] = 0x46; bytes[4] = 0x2D;

        var file = MakeFakeFile("boundary.pdf", "application/pdf", bytes);

        var result = await _sut.SaveAsync(file);

        result.StoredFileName.Should().EndWith(".pdf");
        result.OriginalFileName.Should().Be("boundary.pdf");
    }

    // 7. A null file reference is rejected with a clear error.
    [Fact]
    public async Task SaveAsync_NullFile_ThrowsArgumentException()
    {
        var act = async () => await _sut.SaveAsync(null!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    // 8. A file with a .pdf extension but the wrong MIME type is rejected.
    [Fact]
    public async Task SaveAsync_PdfExtensionButWrongContentType_ThrowsInvalidOperationException()
    {
        // looks like a PDF by name but isnt one by MIME.
        var file = MakeFakeFile("notreally.pdf", "application/octet-stream");

        var act = async () => await _sut.SaveAsync(file);

        // should reject any other MIME type than application/pdf, even if the extension is correct.
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // 9. A file with extension and MIME appears right but contents are not a PDF is rejected.
    [Fact]
    public async Task SaveAsync_PdfExtensionAndMimeButInvalidSignature_ThrowsInvalidOperationException()
    {
        // Extension and MIME are faked correctly but the first bytes are not "%PDF-".
        var file = MakeFakeFile("looks-valid.pdf", "application/pdf", [0x4E, 0x4F, 0x50, 0x45, 0x2D]);

        var act = async () => await _sut.SaveAsync(file);

        // checks magic bytes allowed and the error message explains why.
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*valid PDF*");
    }

    // 10. Uppercase extensions and MIME types are accepted
    [Fact]
    public async Task SaveAsync_UppercaseExtensionAndCaseInsensitiveMime_AllowsUpload()
    {
        // Uppercase both in the filename and in the MIME type
        var file = MakeFakeFile("REPORT.PDF", "Application/PDF");

        var result = await _sut.SaveAsync(file);

        // stored name is lower, original name is preserved with uppercase
        result.StoredFileName.Should().EndWith(".pdf");
        result.OriginalFileName.Should().Be("REPORT.PDF");
    }

    // 11. If the uploads folder has been deleted, the service recreates it and still saves the file.
    [Fact]
    public async Task SaveAsync_WhenUploadDirectoryMissing_RecreatesDirectoryAndSaves()
    {
        // simulate manually deleting the uploads folder after startup.
        var uploadDir = Path.Combine(_tempDir, "uploads", "contracts");
        Directory.Delete(uploadDir, recursive: true);
        Directory.Exists(uploadDir).Should().BeFalse();

        // A normal save call should auto-create the directory.
        var file = MakeFakeFile("recreate-folder.pdf", "application/pdf");
        var result = await _sut.SaveAsync(file);

        // Directory came back and the file is inside it.
        Directory.Exists(uploadDir).Should().BeTrue();
        File.Exists(Path.Combine(uploadDir, result.StoredFileName)).Should().BeTrue();
    }

    // 12. Filenames longer than 255 characters are trimmed to 255 characters.
    [Fact]
    public async Task SaveAsync_FilenameLongerThan255Chars_TrimmedTo255()
    {
        // 300 'a' characters plus ".pdf"
        var longName = new string('a', 300) + ".pdf";
        var file = MakeFakeFile(longName, "application/pdf");

        var result = await _sut.SaveAsync(file);

        // The stored original name must be within the 255 char window.
        result.OriginalFileName.Length.Should().BeLessThanOrEqualTo(255);
    }

    // 13. An existing file can be loaded back from disk with its bytes and original filename.
    [Fact]
    public async Task LoadAsync_ExistingFile_ReturnsBytesAndOriginalName()
    {
        // Save first so theres something to load.
        var file = MakeFakeFile("contract.pdf", "application/pdf");
        var saved = await _sut.SaveAsync(file);

        // Load by stored UUID - original name is supplied separately for the download response.
        var loaded = await _sut.LoadAsync(saved.StoredFileName, "contract.pdf");

        // Full run through returns the bytes, the MIME type, and the original filename.
        loaded.Should().NotBeNull();
        loaded!.ContentType.Should().Be("application/pdf");
        loaded.OriginalFileName.Should().Be("contract.pdf");
        loaded.Content.Should().NotBeEmpty();
    }

    // 14. Loading a file that does not exist returns null instead of throwing.
    [Fact]
    public async Task LoadAsync_NonExistentFile_ReturnsNull()
    {
        // Load a file that was never saved.
        var result = await _sut.LoadAsync("nonexistent.pdf", "whatever.pdf");

        // null lets the controller return a 404 cleanly, no exception handling needed in service.
        result.Should().BeNull();
    }

    // 15. Deleting an existing file removes it from disk.
    [Fact]
    public async Task Delete_ExistingFile_RemovesFromDisk()
    {
        // Save a file so theres something to delete
        var file = MakeFakeFile("todelete.pdf", "application/pdf");
        var saved = await _sut.SaveAsync(file);

        // Confirm the file is on disk before the delete
        var fullPath = Path.Combine(_tempDir, "uploads", "contracts", saved.StoredFileName);
        File.Exists(fullPath).Should().BeTrue();

        // Delete by the stored UUID name
        _sut.Delete(saved.StoredFileName);

        // File is gone from disk.
        File.Exists(fullPath).Should().BeFalse();
    }

    // 16. Deleting a file that does not exist does not throw
    [Fact]
    public void Delete_NonExistentFile_DoesNotThrow()
    {
        var act = () => _sut.Delete("ghost.pdf");

        act.Should().NotThrow();
    }

    // 17. Full save, load, and delete cycle works when called through the IFileStorageService interface.
    [Fact]
    public async Task IFileStorageService_Contract_SaveLoadDelete_WorksThroughInterface()
    {
        // Bind the concrete instance to the interface so only the abstraction is used.
        IFileStorageService service = _sut;

        // save -> load -> delete -> load again all through the interface surface.
        var saved = await service.SaveAsync(MakeFakeFile("contract-interface.pdf", "application/pdf"));

        var loaded = await service.LoadAsync(saved.StoredFileName, "download-name.pdf");

        // Loaded payload carries the supplied download name and the PDF MIME type.
        loaded.Should().NotBeNull();
        loaded!.OriginalFileName.Should().Be("download-name.pdf");
        loaded.ContentType.Should().Be("application/pdf");
        loaded.Content.Should().NotBeEmpty();

        // Delete and then verify the next load returns null.
        service.Delete(saved.StoredFileName);
        var afterDelete = await service.LoadAsync(saved.StoredFileName, "download-name.pdf");
        afterDelete.Should().BeNull();
    }

    // Cleanup — xUnit calls Dispose after every test class instance, so each run starts clean (Xunit.net, 2025b)
    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}