using FluentAssertions;
using GLMS.API.Models;
using GLMS.API.Repositories;
using GLMS.API.Services;
using Moq;

namespace GLMS.Tests.Services;

/*
ClientServiceTests
-> Tests the delete rule on ClientService since a client can only be
   deleted when they have no contracts at all, regardless of status. 
-> The repository that client service needs is mocked (freeCodeCamp.org, 2024)
-> The tests confirm the guard allows the delete through when there are no contracts 
   and blocks it when any contract exists, so the client cannot be deleted from their history.
*/

public class ClientServiceTests
{
    private readonly Mock<IClientRepository> _clientRepoMock = new(); // mock client repository to control the data returned for delete tests

    // Helper which builds the service with the repository it needs mocked.
    private ClientService BuildService() => new(_clientRepoMock.Object);

    // TESTS

    // 1. A client with no contracts can be deleted.
    [Fact]
    public async Task DeleteAsync_WithNoContracts_DeletesClient()
    {
        // Arrange: client loaded with an empty Contracts collection.
        var client = new Client
        {
            Id = 5,
            Name = "Client One",
            Email = "client@example.com",
            Region = "Cape Town",
            Contracts = []
        };

        // Arrange: repo returns this client loaded with its contracts and accepts the delete call.
        _clientRepoMock.Setup(r => r.GetByIdWithContractsAsync(5)).ReturnsAsync(client);
        _clientRepoMock.Setup(r => r.DeleteAsync(5)).Returns(Task.CompletedTask);

        var service = BuildService();

        // Act: run the delete.
        var result = await service.DeleteAsync(5);

        // Assert: check passed and repo delete was called once.
        result.IsValid.Should().BeTrue();
        _clientRepoMock.Verify(r => r.DeleteAsync(5), Times.Once);
    }

    // 2. A client with any contract cannot be deleted, the database row is left alone.
    [Fact]
    public async Task DeleteAsync_WithAnyContract_ReturnsInvalid_NoDelete()
    {
        // Client with one contract — status doesn't matter, any contract blocks the delete.
        var client = new Client
        {
            Id = 6,
            Name = "Client Two",
            Email = "clienttwo@example.com",
            Region = "Johannesburg",
            Contracts =
            [
                new Contract { Id = 10, ClientId = 6, Name = "C1" }
            ]
        };

        _clientRepoMock.Setup(r => r.GetByIdWithContractsAsync(6)).ReturnsAsync(client);

        var service = BuildService();
        var result = await service.DeleteAsync(6);

        // Error message names the blocking count.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("1 contract");

        // Repo delete was never called.
        _clientRepoMock.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }
}