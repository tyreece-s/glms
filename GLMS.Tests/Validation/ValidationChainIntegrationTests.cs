using FluentAssertions;
using GLMS.Web.DTOs;
using GLMS.Web.Models;
using GLMS.Web.Patterns.State;
using GLMS.Web.Patterns.Validation;
using Microsoft.AspNetCore.Http;

namespace GLMS.Tests.Validation;

// Integration tests for the full CoR chain: ContractStatus -> FileType -> CostValidation
// -> Proves SetNext() wiring connects handlers correctly
// -> Proves chain short-circuits at the first failure
// -> Proves a fully valid input passes all three handlers and returns success
public class ValidationChainIntegrationTests
{
    // Builds the full wired chain and returns the head handler
    private static IValidationHandler BuildChain()
    {
        var contractStatus = new ContractStatusHandler();
        var fileType = new FileTypeHandler();
        var cost = new CostValidationHandler();

        contractStatus.SetNext(fileType);
        fileType.SetNext(cost);

        return contractStatus; // head of chain
    }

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

    // 1. Expired contract + valid file + valid cost
    // -> Fails at ContractStatusHandler, FileType and Cost never run
    [Fact]
    public void Chain_ExpiredContract_FailsAtContractStatusHandler()
    {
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

        var result = head.Handle(context);

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Expired");
    }

    // 2. Active contract + .exe file + valid cost
    // -> Passes ContractStatusHandler, fails at FileTypeHandler
    [Fact]
    public void Chain_ActiveContractExeFile_FailsAtFileTypeHandler()
    {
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

        var result = head.Handle(context);

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("PDF");
    }

    // 3. Active contract + valid file + zero cost
    // -> Passes ContractStatusHandler and FileTypeHandler, fails at CostValidationHandler
    [Fact]
    public void Chain_ActiveContractZeroCost_FailsAtCostHandler()
    {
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

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("greater than zero");
    }

    // 4. Active contract + valid file + positive cost -> full chain passes
    [Fact]
    public void Chain_AllValid_ReturnsSuccess()
    {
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

        result.IsValid.Should().BeTrue();
    }

    // 5. Active contract + no file + positive cost -> passes (attachment is optional)
    [Fact]
    public void Chain_AllValidNoAttachment_ReturnsSuccess()
    {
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

        result.IsValid.Should().BeTrue();
    }
}