using FluentAssertions;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using GLMS.Web.Repositories;
using GLMS.Web.Services;
using Moq;

namespace GLMS.Tests.Services;

/*
ContractServiceTests
-> Tests the delete rule on ContractService since a contract can only be
   deleted when it has no service requests. 
-> The repository and file storage service it needs are mocked (Gal Ilinetsky, 2022) (freeCodeCamp.org, 2024)
-> The tests confirm the guard allows the delete through when there are no service requests
   linked to that contract and blocks it when any service requests exists, so the contract cannot
   be deleted from its service request history.
*/

public class ContractServiceTests
{
    private readonly Mock<IContractRepository> _contractRepoMock = new(); // mock contract repo
    private readonly Mock<IFileStorageService> _fileStorageMock = new(); // mock file storage service

    // Helper which builds the service with both dependencies mocked.
    private ContractService BuildService() =>
        new(_contractRepoMock.Object, _fileStorageMock.Object);

    // TESTS

    // 1. A contract with no service requests can be deleted, the PDF (attached or null) is removed from disk and then the row is deleted.
    [Fact]
    public async Task DeleteAsync_WithNoServiceRequests_DeletesContract()
    {
        // Arrange: contract with an attached PDF and an empty ServiceRequests collection.
        var contract = new Contract
        {
            Id = 7,
            Name = "Test Contract",
            ClientId = 1,
            Status = ContractStatus.Active,
            StoredFileName = "uuid-contract.pdf",
            OriginalFileName = "agreement.pdf",
            ServiceRequests = []
        };

        // Arrange: repo returns this contract loaded with its related service requests and accepts the delete call.
        _contractRepoMock.Setup(r => r.GetByIdWithServiceRequestsAsync(7)).ReturnsAsync(contract);
        _contractRepoMock.Setup(r => r.DeleteAsync(7)).Returns(Task.CompletedTask);

        var service = BuildService();

        // Act: run the delete.
        var result = await service.DeleteAsync(7);

        // no linked service requests so the guard should pass and the delete should happen.
        result.IsValid.Should().BeTrue();
        _fileStorageMock.Verify(s => s.Delete("uuid-contract.pdf"), Times.Once);
        _contractRepoMock.Verify(r => r.DeleteAsync(7), Times.Once);
    }

    // 2. A contract that has any service requests cannot be deleted, the file and the database row are both left alone.
    [Fact]
    public async Task DeleteAsync_WithServiceRequests_ReturnsInvalid_NoDelete()
    {
        // Contract with a stored file AND two service requests
        var contract = new Contract
        {
            Id = 8,
            Name = "Blocked Contract",
            ClientId = 1,
            Status = ContractStatus.Active,
            StoredFileName = "uuid-blocked.pdf",
            OriginalFileName = "blocked.pdf",
            ServiceRequests =
            [
                new ServiceRequest { Id = 1, ContractId = 8, Description = "SR1" },
                new ServiceRequest { Id = 2, ContractId = 8, Description = "SR2" }
            ]
        };

        _contractRepoMock.Setup(r => r.GetByIdWithServiceRequestsAsync(8)).ReturnsAsync(contract);

        var service = BuildService();
        var result = await service.DeleteAsync(8);

        // Error message names the blocking count so the user sees why.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("2 service request");

        // no disk delete and no database delete since it has linked service requests.
        _fileStorageMock.Verify(s => s.Delete(It.IsAny<string>()), Times.Never);
        _contractRepoMock.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }
}