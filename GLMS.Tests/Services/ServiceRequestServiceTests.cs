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

// ServiceRequestServiceTests.cs
// Integration-level tests for the full CreateAsync pipeline.
// -> Uses real CoR handlers, real strategy classes — no mocking of patterns
// -> Mocks IServiceRequestRepository, IContractRepository, IExchangeRateProvider
// -> Verifies cross-pattern wiring: CoR -> State -> Strategy -> persist
// (jpreese, n.d.) (Fluent Assertions, 2026) (Round The Code, 2024) (Tripathi, 2024)
public class ServiceRequestServiceTests
{
    // Shared test doubles — reused across tests
    private readonly Mock<IServiceRequestRepository> _serviceReqRepoMock = new();
    private readonly Mock<IContractRepository> _contractRepoMock = new();
    private readonly Mock<IExchangeRateProvider> _rateProviderMock = new();
    private readonly Mock<ILogger<ServiceRequestService>> _loggerMock = new();
    private readonly Mock<IFileStorageService> _fileStorageMock = new();

    // Real strategy instances — pure math, no dependencies, no reason to mock
    private readonly List<ICurrencyConversionStrategy> _strategies = new()
    {
        new UsdToZarStrategy(),
        new EurToZarStrategy()
    };

    // Real handler instances — pure logic, no external dependencies
    // -> Order matches DI registration order: ContractStatus -> FileType -> Cost
    private readonly List<IValidationHandler> _handlers = new()
    {
        new ContractStatusHandler(),
        new FileTypeHandler(),
        new CostValidationHandler()
    };

    // Helper — builds the service under test with shared test doubles
    private ServiceRequestService BuildService() => new(
        _serviceReqRepoMock.Object,
        _contractRepoMock.Object,
        _rateProviderMock.Object,
        _strategies,
        _handlers,
        _loggerMock.Object,
        _fileStorageMock.Object);

    // Helper — builds a contract with a given status and hydrated State
    // -> State must be set here because [NotMapped] — EF never sets it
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

    // Helper — builds a valid ServiceRequestDto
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

    [Fact]
    // Test 1: Active contract + valid USD input -> ZAR math correct, entity persisted
    public async Task CreateAsync_ActiveContract_ValidUsd_SavesAndReturnsSuccess()
    {
        // Arrange
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);
        _rateProviderMock.Setup(r => r.GetRateAsync("USD", "ZAR")).ReturnsAsync(18.50m);

        ServiceRequest? saved = null;
        _serviceReqRepoMock
            .Setup(r => r.AddAsync(It.IsAny<ServiceRequest>()))
            .Callback<ServiceRequest>(sr => saved = sr)
            .Returns(Task.CompletedTask);

        var service = BuildService();

        // Act
        var result = await service.CreateAsync(BuildDto("USD", 100m));

        // Assert: result is success
        result.IsValid.Should().BeTrue();

        // Assert: ZAR math correct — 100 * 18.50 = 1850
        saved.Should().NotBeNull();
        saved!.CostZar.Should().Be(1850m);
        saved.ExchangeRate.Should().Be(18.50m);
        saved.OriginalCurrency.Should().Be("USD");

        // Assert: entity was persisted
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Once);
    }

    [Fact]
    // Test 2: Expired contract -> fails at ContractStatusHandler, no DB write
    public async Task CreateAsync_ExpiredContract_ReturnsInvalid_NoPersist()
    {
        // Arrange
        var contract = BuildContract(ContractStatus.Expired);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);

        var service = BuildService();

        // Act
        var result = await service.CreateAsync(BuildDto());

        // Assert: validation failed with status message
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Expired");

        // Assert: rate provider never called — chain short-circuited before strategy
        _rateProviderMock.Verify(r => r.GetRateAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        // Assert: nothing persisted
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    [Fact]
    // Test 3: Active contract + .exe file -> fails at FileTypeHandler
    public async Task CreateAsync_ExeFile_ReturnsInvalid_NoPersist()
    {
        // Arrange
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);

        // Mock IFormFile with .exe extension
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("malicious.exe");
        fileMock.Setup(f => f.ContentType).Returns("application/octet-stream");
        fileMock.Setup(f => f.Length).Returns(1024);

        var service = BuildService();

        // Act
        var result = await service.CreateAsync(BuildDto(file: fileMock.Object));

        // Assert: validation failed with file type message
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("PDF");

        // Assert: nothing persisted
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    [Fact]
    // Test 4: Active contract + zero cost -> fails at CostValidationHandler
    public async Task CreateAsync_ZeroCost_ReturnsInvalid_NoPersist()
    {
        // Arrange
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);

        var service = BuildService();

        // Act
        var result = await service.CreateAsync(BuildDto(cost: 0m));

        // Assert: validation failed with cost message
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Cost");

        // Assert: nothing persisted
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    [Fact]
    // Test 5: USD input -> rate provider called with "USD", EUR input -> called with "EUR"
    // -> Verifies dictionary resolver routes to correct strategy
    public async Task CreateAsync_StrategySelection_CallsRateProviderWithCorrectCurrency()
    {
        // Arrange
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);
        _rateProviderMock.Setup(r => r.GetRateAsync("USD", "ZAR")).ReturnsAsync(18.50m);
        _rateProviderMock.Setup(r => r.GetRateAsync("EUR", "ZAR")).ReturnsAsync(20.12m);
        _serviceReqRepoMock.Setup(r => r.AddAsync(It.IsAny<ServiceRequest>())).Returns(Task.CompletedTask);

        var service = BuildService();

        // Act: USD
        var usdResult = await service.CreateAsync(BuildDto("USD", 100m));

        // Act: EUR — rebuild service to reset handlers (chain is stateful — SetNext mutates handlers)
        var service2 = BuildService();
        var eurResult = await service2.CreateAsync(BuildDto("EUR", 100m));

        // Assert: both succeeded
        usdResult.IsValid.Should().BeTrue();
        eurResult.IsValid.Should().BeTrue();

        // Assert: rate provider called with the correct currency for each
        _rateProviderMock.Verify(r => r.GetRateAsync("USD", "ZAR"), Times.Once);
        _rateProviderMock.Verify(r => r.GetRateAsync("EUR", "ZAR"), Times.Once);
    }

    [Fact]
    // Test 6: Unknown currency "GBP" -> dictionary miss -> invalid result, no API call
    public async Task CreateAsync_UnknownCurrency_ReturnsInvalid_NoApiCall()
    {
        // Arrange
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);

        var service = BuildService();

        // Act
        var result = await service.CreateAsync(BuildDto("GBP", 100m));

        // Assert: invalid with unsupported currency message
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("GBP");

        // Assert: rate provider never called — rejected before reaching Step 7
        _rateProviderMock.Verify(r => r.GetRateAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        // Assert: nothing persisted
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }

    [Fact]
    // Test 7: Rate provider throws (cold start + API down) -> service returns error, no partial state
    public async Task CreateAsync_RateProviderThrows_ReturnsInvalid_NoPersist()
    {
        // Arrange
        var contract = BuildContract(ContractStatus.Active);
        _contractRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(contract);
        _rateProviderMock
            .Setup(r => r.GetRateAsync("USD", "ZAR"))
            .ThrowsAsync(new InvalidOperationException("API and cache both unavailable."));

        var service = BuildService();

        // Act
        var result = await service.CreateAsync(BuildDto("USD", 100m));

        // Assert: clean error message returned, not an exception
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("unavailable");

        // Assert: nothing persisted — no partial state
        _serviceReqRepoMock.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>()), Times.Never);
    }
}

// References:
// - Fluent Assertions. (2026). Exceptions. [online] Available at: https://fluentassertions.com/exceptions/ [Accessed 17 Apr. 2026].
// - jpreese (n.d.). Best practices for writing unit tests - .NET. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices [Accessed 18 Apr. 2026].
// - Round The Code. (2024). How to use Moq for mocking objects with xUnit and .NET. [online] Available at: https://www.roundthecode.com/dotnet-tutorials/moq-mocking-objects-xunit-dotnet [Accessed 18 Apr. 2026].
// - Tripathi, P. (2024). Test Driven Development: Principles, Practices, and Pragmatic Implementation. [online] Medium. Available at: https://medium.com/@tripathi.pratul/test-driven-development-a27cbea53360 [Accessed 17 Apr. 2026].