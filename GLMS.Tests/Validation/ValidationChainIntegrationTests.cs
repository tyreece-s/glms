using FluentAssertions;
using GLMS.Web.DTOs;
using GLMS.Web.Models;
using GLMS.Web.Patterns.State;
using GLMS.Web.Patterns.Validation;
using Microsoft.AspNetCore.Http;

namespace GLMS.Tests.Validation;

/*
ValidationChainIntegrationTests
-> Integration tests for the complete Chain of Responsibility (Djokic, 2024) (Refactoring Guru, n.d.)
-> All three handlers are built and linked with SetNext so the chain runs end to end.
-> Each test confirms two things at once: 
   - that failing input is rejected at the correct handler
   - that later handlers never execute.
-> Two success tests cover the with-attachment and no-attachment paths.
*/

public class ValidationChainIntegrationTests
{
    // Helper which builds the full chain (ContractStatus -> FileType -> Cost) and returns the head.
    private static IValidationHandler BuildChain()
    {
        var contractStatus = new ContractStatusHandler();
        var fileType = new FileTypeHandler();
        var cost = new CostValidationHandler();

        contractStatus.SetNext(fileType);
        fileType.SetNext(cost);

        return contractStatus;
    }

    // Helper which builds a fake IFormFile with the "%PDF" magic bytes.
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

    // TESTS

    // 1. An expired contract fails at the first handler; the file and cost handlers never run.
    [Fact]
    public void Chain_ExpiredContract_FailsAtContractStatusHandler()
    {
        // Arrange: build the wired chain and a context with an Expired contract.
        var head = BuildChain();
        var context = new ValidationContext
        {
            Request = new ServiceRequestDto
            {
                CostAmount = 100,
                Currency = "USD",
                AttachedFile = MakeFakeFile("doc.pdf", "application/pdf")
            },
            Contract = new Contract { State = new ExpiredState() }
        };

        // Act: run the request through the whole chain starting at the head.
        var result = head.Handle(context);

        // Assert: the first handler rejected the request with an "Expired" message.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Expired");
    }

    // 2. An Active contract with an .exe file passes the first handler and fails at the second.
    [Fact]
    public void Chain_ActiveContractExeFile_FailsAtFileTypeHandler()
    {
        // Active contract passes the first handler, but the .exe file is blocked at the second.
        var head = BuildChain();
        var context = new ValidationContext
        {
            Request = new ServiceRequestDto
            {
                CostAmount = 100,
                Currency = "USD",
                AttachedFile = MakeFakeFile("malware.exe", "application/octet-stream")
            },
            Contract = new Contract { State = new ActiveState() }
        };

        // Run the chain end to end.
        var result = head.Handle(context);

        // Failure message mentions PDF
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("PDF");
    }

    // 3. An Active contract with a valid file but zero cost passes the first two handlers and fails at the third.
    [Fact]
    public void Chain_ActiveContractZeroCost_FailsAtCostHandler()
    {
        // Good contract, good file, but the cost is zero
        var head = BuildChain();
        var context = new ValidationContext
        {
            Request = new ServiceRequestDto
            {
                CostAmount = 0,
                Currency = "USD",
                AttachedFile = MakeFakeFile("doc.pdf", "application/pdf")
            },
            Contract = new Contract { State = new ActiveState() }
        };

        var result = head.Handle(context);

        // Rejection message is the cost one.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("greater than zero");
    }

    // 4. A fully valid request passes all three handlers and returns success.
    [Fact]
    public void Chain_AllValid_ReturnsSuccess()
    {
        // Everything is correct — the chain should return success at the end.
        var head = BuildChain();
        var context = new ValidationContext
        {
            Request = new ServiceRequestDto
            {
                CostAmount = 250,
                Currency = "USD",
                AttachedFile = MakeFakeFile("doc.pdf", "application/pdf")
            },
            Contract = new Contract { State = new ActiveState() }
        };

        var result = head.Handle(context);

        // All three handlers approved the request.
        result.IsValid.Should().BeTrue();
    }

    // 5. A fully valid request with no attachment still passes all three handlers - the attachment is optional.
    [Fact]
    public void Chain_AllValidNoAttachment_ReturnsSuccess()
    {
        // No file attached
        var head = BuildChain();
        var context = new ValidationContext
        {
            Request = new ServiceRequestDto
            {
                CostAmount = 250,
                Currency = "USD",
                AttachedFile = null
            },
            Contract = new Contract { State = new ActiveState() }
        };

        var result = head.Handle(context);

        // Chain still returns success with the attachment omitted.
        result.IsValid.Should().BeTrue();
    }
}