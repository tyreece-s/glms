using GLMS.Web.DTOs;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using GLMS.Web.Patterns.State;
using GLMS.Web.Patterns.Strategy;
using GLMS.Web.Patterns.Validation;
using GLMS.Web.Repositories;
using GLMS.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace GLMS.Tests.Services;

/*
ServiceRequestService Tests
-> Tests the entire ServiceRequestService layer.
-> ServiceRequestService is where the three patterns (State, CoR, Strategy) come together (Oussama Belhadi, 2025).
-> These tests build the service with real handlers and strategy classes, and mock only the dependancies
   it needs(repositories, rate provider, file storage, logger) (Gal Ilinetsky, 2022).
-> Doing this lets us test the integration of the patterns while external systems stay under the test's control (freeCodeCamp.org, 2024).
-> The CreateAsync tests cover the full validation pipeline and the currency conversion flow. 
-> The DeleteAsync tests cover the delete guard rule and the cascade that removes the associated PDF from disk.
 */

public class ServiceRequestServiceTests
{
    // Mocked repositories, HTTP rate provider, logger, file storage.
    private readonly Mock<IServiceRequestRepository> _serviceReqRepoMock = new();
    private readonly Mock<IContractRepository> _contractRepoMock = new();
    private readonly Mock<IExchangeRateProvider> _rateProviderMock = new();
    private readonly Mock<ILogger<ServiceRequestService>> _loggerMock = new();
    private readonly Mock<IFileStorageService> _fileStorageMock = new();

    // Actual strategy classes, same list registered in Program.cs
    private readonly List<ICurrencyConversionStrategy> _strategies =
    [
        new UsdToZarStrategy(),
        new EurToZarStrategy()
    ];

    // Actual CoR validation handler classes, same order registered in Program.cs
    private readonly List<IValidationHandler> _handlers =
    [
        new ContractStatusHandler(),
        new FileTypeHandler(),
        new CostValidationHandler()
    ];

    // Helper which builds the service with the mocks and the real strategy/handler lists.
    private ServiceRequestService BuildService() => new(
        _serviceReqRepoMock.Object,
        _contractRepoMock.Object,
        _rateProviderMock.Object,
        _strategies,
        _handlers,
        _loggerMock.Object,
        _fileStorageMock.Object);

    // Helper which builds a contract with the matching State resolved by the factory (Khan, 2023)
    private static Contract BuildContract(ContractStatus status) => new()
    {
        Id = 1,
        Name = "Test Contract",
        ClientId = 1,
        StartDate = DateTime.UtcNow.AddDays(-30),
        EndDate = DateTime.UtcNow.AddDays(30),
        ServiceLevel = ServiceLevel.Standard,
        Status = status,
        State = ContractStateFactory.Create(status)
    };

    // Helper which builds a ServiceRequestDto with defaults and optional overrides.
    private static ServiceRequestDto BuildDto(
        string currency = "USD",
        decimal cost = 100m,
        IFormFile? file = null) => new()
        {
            ContractId = 1,
            Description = "Test service request",
            CostAmount = cost,
            Currency = currency,
            AttachedFile = file
        };

    // TESTS

    // 1. An Active contract with a valid USD request flows through validation, calls the correct strategy, and the calculated ZAR amount is saved to the database.
    [Fact]
    public async Task CreateAsync_ActiveContract_ValidUsd_SavesAndReturnsSuccess()
    {
        // Arrange: 
        // -> contract repo returns an Active contract
        // -> rate provider returns a fixed USD:ZAR rate
        // -> service request repo captures whatever entity the service tries to save.

        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);
        _rateProviderMock.Setup(r => r.GetRateAsync("USD", "ZAR")).ReturnsAsync(18.50m);

        ServiceRequest? saved = null;
        _serviceReqRepoMock
            .Setup(r => r.AddAsync(It.IsAny<ServiceRequest>()))
            .Callback<ServiceRequest>(sr => saved = sr)
            .Returns(Task.CompletedTask);

        var service = BuildService();

        // Act: run the full CreateAsync pipeline.
        var result = await service.CreateAsync(BuildDto("USD", 100m));

        // Assert: overall result is success.
        result.IsValid.Should().BeTrue();

        // Assert: the ZAR maths is correct (100 * 18.50 = 1850) and the currency metadata was stored.
        saved.Should().NotBeNull();
        saved!.CostZar.Should().Be(1850m);
        saved.ExchangeRate.Should().Be(18.50m);
        saved.OriginalCurrency.Should().Be("USD");

        // Assert: the service request was actually saved once.
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Once);
    }

    // 2. A request against an Expired contract is rejected at the first validation handler, the rate provider and repository are never called.
    [Fact]
    public async Task CreateAsync_ExpiredContract_ReturnsInvalid_NoPersist()
    {
        // Call the repo to return an Expired contract
        var contract = BuildContract(ContractStatus.Expired);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);

        var service = BuildService();
        var result = await service.CreateAsync(BuildDto());

        // Chain stopped at the first handler with an "Expired" message.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Expired");

        // Rate provider was never reached because the chain stopped earlier.
        _rateProviderMock.Verify(r => r.GetRateAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        // Nothing was saved to the database.
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    // 3. A request with an .exe file is rejected at the file-type handler, nothing is saved.
    [Fact]
    public async Task CreateAsync_ExeFile_ReturnsInvalid_NoPersist()
    {
        // Active contract so the first handler passes
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);

        // Fake form file with a .exe extension and an octet-stream MIME type.
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("malicious.exe");
        fileMock.Setup(f => f.ContentType).Returns("application/octet-stream");
        fileMock.Setup(f => f.Length).Returns(1024);

        var service = BuildService();
        var result = await service.CreateAsync(BuildDto(file: fileMock.Object));

        // Rejected with the pdf specific error message from FileTypeHandler.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("PDF");

        // No database write happened.
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    // 4. A request with zero cost is rejected at the cost handler, nothing is saved.
    [Fact]
    public async Task CreateAsync_ZeroCost_ReturnsInvalid_NoPersist()
    {
        // Active contract + no file — only the zero cost should cause the failure.
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);

        var service = BuildService();
        var result = await service.CreateAsync(BuildDto(cost: 0m));

        // Rejected at the cost handler, with an error that mentions "Cost".
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Cost");

        // No database write happened.
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    // 5. The dictionary lookup picks the correct strategy for each currency: USD routes to the USD strategy, EUR to the EUR strategy etc.
    [Fact]
    public async Task CreateAsync_StrategySelection_CallsRateProviderWithCorrectCurrency()
    {
        // Active contract + mocked rate per currency so the test can tell them apart.
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);
        _rateProviderMock.Setup(r => r.GetRateAsync("USD", "ZAR")).ReturnsAsync(18.50m);
        _rateProviderMock.Setup(r => r.GetRateAsync("EUR", "ZAR")).ReturnsAsync(20.12m);
        _serviceReqRepoMock.Setup(r => r.AddAsync(It.IsAny<ServiceRequest>())).Returns(Task.CompletedTask);

        // Run the USD flow
        var service = BuildService();
        var usdResult = await service.CreateAsync(BuildDto("USD", 100m));

        // Rebuild the service for the EUR flow so the chain wiring starts fresh
        var service2 = BuildService();
        var eurResult = await service2.CreateAsync(BuildDto("EUR", 100m));

        // Both runs succeeded
        usdResult.IsValid.Should().BeTrue();
        eurResult.IsValid.Should().BeTrue();

        // Each currency triggered its own provider call exactly once
        _rateProviderMock.Verify(r => r.GetRateAsync("USD", "ZAR"), Times.Once);
        _rateProviderMock.Verify(r => r.GetRateAsync("EUR", "ZAR"), Times.Once);
    }

    // 6. A request for a currency with no registered strategy (e.g. GBP) is rejected without calling the API.
    [Fact]
    public async Task CreateAsync_UnknownCurrency_ReturnsInvalid_NoApiCall()
    {
        // Active contract + GBP currency — e.g. no GbpToZarStrategy is registered, so the lookup should fail
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);

        var service = BuildService();
        var result = await service.CreateAsync(BuildDto("GBP", 100m));

        // Missing strategy becomes a clean validation failure, not an unhandled exception
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("GBP");

        // Rate provider was never called because the service exited before the conversion step
        _rateProviderMock.Verify(r => r.GetRateAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        // Nothing was saved to the database.
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    // 7. If the rate provider and cache both fail, the service returns a friendly error and does not save a partial record.
    [Fact]
    public async Task CreateAsync_RateProviderThrows_ReturnsInvalid_NoPersist()
    {
        // live API is down + the cache is empty, so the provider throws error
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);
        _rateProviderMock
            .Setup(r => r.GetRateAsync("USD", "ZAR"))
            .ThrowsAsync(new InvalidOperationException("API and cache both unavailable."));

        var service = BuildService();
        var result = await service.CreateAsync(BuildDto("USD", 100m));

        // The service converts the exception into a validation failure
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("unavailable");

        // No partial row was written when the conversion step failed
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    // 8. If file storage fails after validation passes, the database row is not created.
    [Fact]
    public async Task CreateAsync_FileStorageThrows_ReturnsInvalid_NoPersist()
    {
        // Set up everything before the storage step to succeed
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);
        _rateProviderMock.Setup(r => r.GetRateAsync("USD", "ZAR")).ReturnsAsync(18.50m);

        // FileTypeHandler will see a valid .pdf + MIME and pass, FileStorageService will then throw.
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("looks-valid.pdf");
        fileMock.Setup(f => f.ContentType).Returns("application/pdf");
        fileMock.Setup(f => f.Length).Returns(1024);

        _fileStorageMock
            .Setup(s => s.SaveAsync(It.IsAny<IFormFile>()))
            .ThrowsAsync(new InvalidOperationException("File is not a valid PDF."));

        var service = BuildService();
        var result = await service.CreateAsync(BuildDto("USD", 100m, file: fileMock.Object));

        // Storage failure is caught and turned into a validation result — no raw exceptions
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("valid PDF");

        // Storage failure cancels the create and nothing gets saved.
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    // 9. Deleting a Pending service request that has an attached file removes the file from disk and the row from the database.
    [Fact]
    public async Task DeleteAsync_WithAttachedFile_DeletesFileAndRecord()
    {
        // Existing service request with a stored PDF and a Pending status
        var existing = new ServiceRequest
        {
            Id = 42,
            ContractId = 1,
            Description = "Test",
            Status = ServiceRequestStatus.Pending,
            StoredFileName = "uuid-abc.pdf",
            OriginalFileName = "original.pdf"
        };

        _serviceReqRepoMock.Setup(r => r.GetByIdAsync(42)).ReturnsAsync(existing);
        _serviceReqRepoMock.Setup(r => r.DeleteAsync(42)).Returns(Task.CompletedTask);

        var service = BuildService();
        var result = await service.DeleteAsync(42);

        // Guard allows the delete because status is Pending.
        result.IsValid.Should().BeTrue();

        // File on disk was removed using its stored UUID name.
        _fileStorageMock.Verify(s => s.Delete("uuid-abc.pdf"), Times.Once);

        // Database row was also removed.
        _serviceReqRepoMock.Verify(r => r.DeleteAsync(42), Times.Once);
    }

    // 10. Deleting a service request with status that is not Pending is rejected, neither the file nor the database row is touched.
    [Theory] // (Round The Code, 2025)
    [InlineData(ServiceRequestStatus.InProgress)] 
    [InlineData(ServiceRequestStatus.Completed)]
    [InlineData(ServiceRequestStatus.Cancelled)]
    public async Task DeleteAsync_NonPendingStatus_ReturnsInvalid_NoDelete(ServiceRequestStatus status)
    {
        // Existing service request with a stored file, but a non-Pending status
        var existing = new ServiceRequest
        {
            Id = 99,
            ContractId = 1,
            Description = "Test",
            Status = status,
            StoredFileName = "uuid-blocked.pdf",
            OriginalFileName = "blocked.pdf"
        };

        _serviceReqRepoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync(existing);

        var service = BuildService();
        var result = await service.DeleteAsync(99);

        // Should blocks the delete with an error message naming the status.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain(status.ToString());

        // no disk delete and no database delete since status is not pending
        _fileStorageMock.Verify(s => s.Delete(It.IsAny<string>()), Times.Never);
        _serviceReqRepoMock.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }
}