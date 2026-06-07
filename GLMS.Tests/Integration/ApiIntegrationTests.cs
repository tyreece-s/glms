using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using GLMS.API.Data;
using GLMS.API.Enums;
using GLMS.API.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace GLMS.Tests.Integration;

/*
ApiIntegrationTests:
-> Spin up GLMS.API in-memory via WebApplicationFactory (tdykstra, 2025c)
-> Verifies REST contracts: correct status codes, JSON shape, data integrity (Antunes, 2021)
-> Auth scenarios prove 401 (unauthenticated) and 403 (wrong role) are enforced (Openclassrooms.com, 2017)
*/

/* IClassFixture shares one GlmsApiFactory instance across all tests in this class (Xunit.net, 2025b) */
public class ApiIntegrationTests(GlmsApiFactory factory) : IClassFixture<GlmsApiFactory>
{
    // Case-insensitive JSON for comparing enum values like "Active"
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    /* JWT helpers */

    // Builds a valid signed JWT for the given role, optionally including a clientId claim
    private static string MintToken(string role, int? clientId = null, string? firebaseUuid = null)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GlmsApiFactory.TestJwtKey));
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, firebaseUuid ?? $"firebase-{Guid.NewGuid()}"),
            new(ClaimTypes.Email, "test@glms.local"),
            new(ClaimTypes.Name, "TestUser"),
            new(ClaimTypes.Role, role)
        };
        if (clientId.HasValue)
            claims.Add(new("clientId", clientId.Value.ToString()));

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Creates an HttpClient that sends the given Bearer token on every request
    private HttpClient ClientWithToken(string role, int? clientId = null, string? firebaseUuid = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", MintToken(role, clientId, firebaseUuid));
        return client;
    }

    /* Seed helpers */

    // Seeds a Client row directly into the InMemory DB and returns its auto-generated Id
    private async Task<int> SeedClientAsync(string name = "Seeded Client")
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GlmsDbContext>();
        var client = new Client { Name = name, Email = "seed@glms.local", Region = "ZA" };
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        return client.Id;
    }

    // Seeds a Contract row directly and returns its auto-generated Id
    private async Task<int> SeedContractAsync(int clientId, ContractStatus status = ContractStatus.Draft)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GlmsDbContext>();
        var contract = new Contract
        {
            Name = $"Contract-{Guid.NewGuid()}",
            ClientId = clientId,
            StartDate = DateTime.Today.AddYears(-1),
            EndDate = DateTime.Today.AddYears(1),
            ServiceLevel = ServiceLevel.Standard,
            Status = status
        };
        db.Contracts.Add(contract);
        await db.SaveChangesAsync();
        return contract.Id;
    }

    // Seeds a ServiceRequest row directly and returns its auto-generated Id
    private async Task<int> SeedServiceRequestAsync(int contractId, ServiceRequestStatus status = ServiceRequestStatus.Pending)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GlmsDbContext>();
        var sr = new ServiceRequest
        {
            ContractId = contractId,
            Description = "Seeded service request",
            CostOriginal = 500m,
            CostZar = 500m,
            OriginalCurrency = "ZAR",
            Status = status
        };
        db.ServiceRequests.Add(sr);
        await db.SaveChangesAsync();
        return sr.Id;
    }

    // Seeds a User row directly and returns the seeded User
    private async Task<User> SeedUserAsync(string firebaseUuid, UserRole role = UserRole.Manager, int? clientId = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GlmsDbContext>();
        var user = new User
        {
            Name = "Seeded User",
            Username = "seeded",
            Email = "seeded@glms.local",
            FirebaseUuid = firebaseUuid,
            Role = role,
            ClientId = clientId
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /* Clients */

    /* 1. GET /api/clients with valid auth returns 200 and a JSON array */
    [Fact]
    public async Task GetClients_WithManagerAuth_Returns200AndJsonArray()
    {
        var http = ClientWithToken("Manager"); // JWT with Manager role

        var response = await http.GetAsync("/api/clients"); // Make a real HTTP request to the in-memory API

        response.StatusCode.Should().Be(HttpStatusCode.OK); // Verify we got a 200 OK
        var body = await response.Content.ReadAsStringAsync(); // Read the response body as a string
        using var doc = JsonDocument.Parse(body); // Parse the body as JSON
        doc.RootElement.ValueKind.Should().Be(JsonValueKind.Array); // Verify the root of the JSON is an array
    }

    /* 2. POST /api/clients with valid body returns 201 with an Id in the response */
    [Fact]
    public async Task PostClient_WithManagerAuth_Returns201WithId()
    {
        var http = ClientWithToken("Manager");
        var payload = new { name = "Acme Corp", email = "acme@corp.com", region = "ZA" };

        var response = await http.PostAsJsonAsync("/api/clients", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.GetProperty("id").GetInt32().Should().BeGreaterThan(0);
    }

    /* 3. POST then GET data integrity —> created client is retrievable with same values */
    [Fact]
    public async Task PostThenGetClient_DataIntegrity()
    {
        var http = ClientWithToken("Manager");
        var payload = new { name = "DataIntegrity Ltd", email = "di@glms.local", region = "GP" };

        var postResponse = await http.PostAsJsonAsync("/api/clients", payload);
        postResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = JsonSerializer.Deserialize<JsonElement>(
            await postResponse.Content.ReadAsStringAsync(), JsonOpts);
        int id = created.GetProperty("id").GetInt32();

        var getResponse = await http.GetAsync($"/api/clients/{id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var fetched = JsonSerializer.Deserialize<JsonElement>(
            await getResponse.Content.ReadAsStringAsync(), JsonOpts);
        fetched.GetProperty("name").GetString().Should().Be("DataIntegrity Ltd");
        fetched.GetProperty("region").GetString().Should().Be("GP");
    }

    /* 4. GET /api/clients/{id} -> 404 when the client does not exist */
    [Fact]
    public async Task GetClientById_WithNonExistentId_Returns404()
    {
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync("/api/clients/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 5. PUT /api/clients/{id} updates the client and returns 204 */
    [Fact]
    public async Task PutClient_WithManagerAuth_Returns204AndUpdates()
    {
        int id = await SeedClientAsync("OldName");
        var http = ClientWithToken("Manager");
        var payload = new { name = "UpdatedName", email = "updated@glms.local", region = "WC" };

        var putResponse = await http.PutAsJsonAsync($"/api/clients/{id}", payload);
        putResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify the name actually changed
        var getResponse = await http.GetAsync($"/api/clients/{id}");
        var body = JsonSerializer.Deserialize<JsonElement>(
            await getResponse.Content.ReadAsStringAsync(), JsonOpts);
        body.GetProperty("name").GetString().Should().Be("UpdatedName");
    }

    /* 6. DELETE /api/clients/{id} with no contracts returns 204 */
    [Fact]
    public async Task DeleteClient_WithNoContracts_Returns204()
    {
        int id = await SeedClientAsync("ToDelete");
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync($"/api/clients/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    /* 7. DELETE /api/clients/{id} that still has contracts returns 409 Conflict */
    [Fact]
    public async Task DeleteClient_WithContracts_Returns409()
    {
        int clientId = await SeedClientAsync("ClientWithContracts");
        await SeedContractAsync(clientId);
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync($"/api/clients/{clientId}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    /* Contracts */

    /* 8. GET /api/contracts with no filter returns 200 and a JSON array */
    [Fact]
    public async Task GetContracts_NoFilter_Returns200AndJsonArray()
    {
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync("/api/contracts");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.ValueKind.Should().Be(JsonValueKind.Array);
    }

    /* 9. GET /api/contracts?status=Active returns only Active contracts */
    [Fact]
    public async Task GetContracts_FilteredByActive_ReturnsOnlyActiveContracts()
    {
        int clientId = await SeedClientAsync("FilterClient");
        await SeedContractAsync(clientId, ContractStatus.Active);
        await SeedContractAsync(clientId, ContractStatus.Draft);

        var http = ClientWithToken("Manager");
        var response = await http.GetAsync("/api/contracts?status=Active");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.GetArrayLength().Should().BeGreaterThan(0, "the seeded Active contract must appear");
        foreach (var element in doc.RootElement.EnumerateArray())
            element.GetProperty("status").GetString().Should().Be("Active");
    }

    /* 10. GET /api/contracts/{id} returns 200 with contract details */
    [Fact]
    public async Task GetContractById_WithValidId_Returns200()
    {
        int clientId = await SeedClientAsync("ContractOwner");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Draft);
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync($"/api/contracts/{contractId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), JsonOpts);
        body.GetProperty("id").GetInt32().Should().Be(contractId);
    }

    /* 11. GET /api/contracts/{id} -> 404 when the contract does not exist */
    [Fact]
    public async Task GetContractById_WithNonExistentId_Returns404()
    {
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync("/api/contracts/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 12. POST /api/contracts with valid multipart form returns 201 */
    [Fact]
    public async Task PostContract_WithManagerAuth_Returns201()
    {
        int clientId = await SeedClientAsync("ContractClient");
        var http = ClientWithToken("Manager");

        using var form = new MultipartFormDataContent
        {
            { new StringContent("New Contract"), "name" },
            { new StringContent(clientId.ToString()), "clientId" },
            { new StringContent(DateTime.Today.AddYears(-1).ToString("o")), "startDate" },
            { new StringContent(DateTime.Today.AddYears(1).ToString("o")), "endDate" },
            { new StringContent("Standard"), "serviceLevel" },
            { new StringContent("Draft"), "status" }
        };

        var response = await http.PostAsync("/api/contracts", form);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), JsonOpts);
        body.GetProperty("id").GetInt32().Should().BeGreaterThan(0);
    }

    /* 13. PUT /api/contracts/{id} updates the contract and returns 204 */
    [Fact]
    public async Task PutContract_WithManagerAuth_Returns204()
    {
        int clientId = await SeedClientAsync("PutContractClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Draft);
        var http = ClientWithToken("Manager");

        using var form = new MultipartFormDataContent
        {
            { new StringContent("Updated Contract Name"), "name" },
            { new StringContent(clientId.ToString()), "clientId" },
            { new StringContent(DateTime.Today.AddYears(-1).ToString("o")), "startDate" },
            { new StringContent(DateTime.Today.AddYears(1).ToString("o")), "endDate" },
            { new StringContent("Premium"), "serviceLevel" },
            { new StringContent("Draft"), "status" }
        };

        var response = await http.PutAsync($"/api/contracts/{contractId}", form);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    /* 14. PATCH /api/contracts/{id}/status transitions the status and returns 204 */
    [Fact]
    public async Task PatchContractStatus_WithManagerAuth_Returns204AndTransitions()
    {
        int clientId = await SeedClientAsync("StatusClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Draft);
        var http = ClientWithToken("Manager");

        var patchResponse = await http.PatchAsJsonAsync($"/api/contracts/{contractId}/status", new { status = "Active" });
        patchResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify the transition by reading the contract back
        var getResponse = await http.GetAsync($"/api/contracts/{contractId}");
        var body = JsonSerializer.Deserialize<JsonElement>(
            await getResponse.Content.ReadAsStringAsync(), JsonOpts);
        body.GetProperty("status").GetString().Should().Be("Active");
    }

    /* 15. DELETE /api/contracts/{id} with no service requests returns 204 */
    [Fact]
    public async Task DeleteContract_WithNoServiceRequests_Returns204()
    {
        int clientId = await SeedClientAsync("DeleteContractClient");
        int contractId = await SeedContractAsync(clientId);
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync($"/api/contracts/{contractId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    /* 16. DELETE /api/contracts/{id} that still has service requests returns 409 */
    [Fact]
    public async Task DeleteContract_WithServiceRequests_Returns409()
    {
        int clientId = await SeedClientAsync("ContractWithSRs");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        await SeedServiceRequestAsync(contractId);
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync($"/api/contracts/{contractId}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    /* 17. Client role -> GET /api/contracts returns only contracts belonging to their ClientId */
    [Fact]
    public async Task GetContracts_AsClientRole_ReturnsOnlyOwnContracts()
    {
        int clientAId = await SeedClientAsync("ClientA");
        int clientBId = await SeedClientAsync("ClientB");
        await SeedContractAsync(clientAId, ContractStatus.Active);
        await SeedContractAsync(clientBId, ContractStatus.Active);

        var http = ClientWithToken("Client", clientId: clientAId);
        var response = await http.GetAsync("/api/contracts");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        foreach (var element in doc.RootElement.EnumerateArray())
            element.GetProperty("clientId").GetInt32().Should().Be(clientAId,
                "Client role must only see their own contracts");
    }

    /* 18. Client role -> GET /api/contracts/{id} on another client's contract returns 403 */
    [Fact]
    public async Task GetContractById_AsClientRole_CrossClientContract_Returns403()
    {
        int clientAId = await SeedClientAsync("CrossA");
        int clientBId = await SeedClientAsync("CrossB");
        int clientBContractId = await SeedContractAsync(clientBId, ContractStatus.Active);

        // ClientA tries to read ClientB's contract
        var http = ClientWithToken("Client", clientId: clientAId);
        var response = await http.GetAsync($"/api/contracts/{clientBContractId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /*  Service Requests */

    /* 19. GET /api/servicerequests returns 200 and a JSON array */
    [Fact]
    public async Task GetServiceRequests_WithManagerAuth_Returns200AndJsonArray()
    {
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync("/api/servicerequests");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.ValueKind.Should().Be(JsonValueKind.Array);
    }

    /* 20. GET /api/servicerequests/{id} returns 200 with the seeded service request */
    [Fact]
    public async Task GetServiceRequestById_WithValidId_Returns200()
    {
        int clientId = await SeedClientAsync("SRClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        int srId = await SeedServiceRequestAsync(contractId);
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync($"/api/servicerequests/{srId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), JsonOpts);
        body.GetProperty("id").GetInt32().Should().Be(srId);
    }

    /* 21. GET /api/servicerequests/{id} -> 404 when the service request does not exist */
    [Fact]
    public async Task GetServiceRequestById_WithNonExistentId_Returns404()
    {
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync("/api/servicerequests/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 22. GET /api/servicerequests/bycontract/{contractId} returns all SRs for that contract */
    [Fact]
    public async Task GetServiceRequestsByContract_Returns200WithSeededSR()
    {
        int clientId = await SeedClientAsync("ByContractClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        await SeedServiceRequestAsync(contractId);
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync($"/api/servicerequests/bycontract/{contractId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.GetArrayLength().Should().BeGreaterThan(0);
    }

    /* 23. POST /api/servicerequests on an Active contract succeeds and returns 201 */
    [Fact]
    public async Task PostServiceRequest_OnActiveContract_Returns201()
    {
        int clientId = await SeedClientAsync("ActiveSRClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        var http = ClientWithToken("Manager");

        using var form = new MultipartFormDataContent
        {
            { new StringContent(contractId.ToString()), "contractId" },
            { new StringContent("Integration test service request"), "description" },
            { new StringContent("250"), "costAmount" },
            { new StringContent("USD"), "currency" }
        };

        var response = await http.PostAsync("/api/servicerequests", form);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    /* 24. POST /api/servicerequests on a non-Active contract is rejected with 400 — covers Draft, Expired, and OnHold */
    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.Expired)]
    [InlineData(ContractStatus.OnHold)]
    public async Task PostServiceRequest_OnNonActiveContract_Returns400(ContractStatus status)
    {
        int clientId = await SeedClientAsync($"NonActiveClient-{status}");
        int contractId = await SeedContractAsync(clientId, status);
        var http = ClientWithToken("Manager");

        using var form = new MultipartFormDataContent
        {
            { new StringContent(contractId.ToString()), "contractId" },
            { new StringContent("Test description"), "description" },
            { new StringContent("100"), "costAmount" },
            { new StringContent("USD"), "currency" }
        };

        var response = await http.PostAsync("/api/servicerequests", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /* 25. PUT /api/servicerequests/{id} updates the service request and returns 204 */
    [Fact]
    public async Task PutServiceRequest_WithManagerAuth_Returns204()
    {
        int clientId = await SeedClientAsync("PutSRClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        int srId = await SeedServiceRequestAsync(contractId);
        var http = ClientWithToken("Manager");

        using var form = new MultipartFormDataContent
        {
            { new StringContent("Updated description"), "description" },
            { new StringContent("InProgress"), "status" }
        };

        var response = await http.PutAsync($"/api/servicerequests/{srId}", form);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    /* 26. DELETE /api/servicerequests/{id} on a Pending request returns 204 */
    [Fact]
    public async Task DeleteServiceRequest_WhenPending_Returns204()
    {
        int clientId = await SeedClientAsync("DeleteSRClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        int srId = await SeedServiceRequestAsync(contractId, ServiceRequestStatus.Pending);
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync($"/api/servicerequests/{srId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    /* 27. DELETE /api/servicerequests/{id} on a non-Pending request returns 409 Conflict — covers InProgress, Completed, and Cancelled */
    [Theory]
    [InlineData(ServiceRequestStatus.InProgress)]
    [InlineData(ServiceRequestStatus.Completed)]
    [InlineData(ServiceRequestStatus.Cancelled)]
    public async Task DeleteServiceRequest_WhenStatusNotPending_Returns409(ServiceRequestStatus status)
    {
        int clientId = await SeedClientAsync($"ConflictSRClient-{status}");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        int srId = await SeedServiceRequestAsync(contractId, status);
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync($"/api/servicerequests/{srId}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    /*  Users */

    /* 28. GET /api/users as Admin returns 200 and a JSON array */
    [Fact]
    public async Task GetUsers_AsAdmin_Returns200AndJsonArray()
    {
        var http = ClientWithToken("Admin");

        var response = await http.GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.ValueKind.Should().Be(JsonValueKind.Array);
    }

    /* 29. GET /api/users as Manager (non-Admin) returns 403 */
    [Fact]
    public async Task GetUsers_AsManager_Returns403()
    {
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /* 30. GET /api/users/profile returns the profile for the authenticated user */
    [Fact]
    public async Task GetUserProfile_WithSeededUser_Returns200WithCorrectEmail()
    {
        const string uuid = "firebase-profile-test-uuid";
        await SeedUserAsync(uuid, UserRole.Manager);
        var http = ClientWithToken("Manager", firebaseUuid: uuid);

        var response = await http.GetAsync("/api/users/profile");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), JsonOpts);
        body.GetProperty("email").GetString().Should().Be("seeded@glms.local");
    }

    /* 31. PATCH /api/users/{id}/role as Admin assigns a role and returns 204 */
    [Fact]
    public async Task PatchUserRole_AsAdmin_Returns204()
    {
        const string uuid = "firebase-role-patch-uuid";
        var user = await SeedUserAsync(uuid, UserRole.Unassigned);
        var http = ClientWithToken("Admin");

        var response = await http.PatchAsJsonAsync($"/api/users/{user.Id}/role", new { role = "Sales" });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    /*  Auth */

    /* 32. POST /api/auth/login with a missing body returns 400 (model validation, no Firebase call) */
    [Fact]
    public async Task PostAuthLogin_WithMissingFields_Returns400()
    {
        var http = factory.CreateClient(); // anonymous —> auth endpoints are [AllowAnonymous]
        var payload = new { };             // empty —> missing required Email + Password

        var response = await http.PostAsJsonAsync("/api/auth/login", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /*  Auth / RBAC */

    /* 33. Unauthenticated request returns 401 */
    [Fact]
    public async Task GetClients_WithNoAuth_Returns401()
    {
        var http = factory.CreateClient(); // no Authorization header

        var response = await http.GetAsync("/api/clients");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /* 34. Authenticated user with wrong role returns 403 */
    [Fact]
    public async Task GetClients_AsUnassigned_Returns403()
    {
        // "Unassigned" is authenticated but not in any data-access policy
        var http = ClientWithToken("Unassigned");

        var response = await http.GetAsync("/api/clients");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /*  RBAC Theory —> role coverage  */

    /* 35. GET /api/clients is accessible to all SalesOrAbove roles */
    [Theory]
    [InlineData("Admin")]
    [InlineData("Manager")]
    [InlineData("Sales")]
    public async Task GetClients_AsAuthorizedRole_Returns200(string role)
    {
        var http = ClientWithToken(role);

        var response = await http.GetAsync("/api/clients");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /* 36. POST /api/clients is blocked for roles below Manager */
    [Theory]
    [InlineData("Sales")]
    [InlineData("Unassigned")]
    public async Task PostClient_AsBelowManagerRole_Returns403(string role)
    {
        var http = ClientWithToken(role);
        var payload = new { name = "Blocked Corp", email = "blocked@corp.com", region = "ZA" };

        var response = await http.PostAsJsonAsync("/api/clients", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /* 37. GET /api/contracts?status=X returns only contracts with that status — covers all non-Active statuses */
    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.Expired)]
    [InlineData(ContractStatus.OnHold)]
    public async Task GetContracts_FilteredByStatus_ReturnsOnlyThatStatus(ContractStatus status)
    {
        int clientId = await SeedClientAsync($"StatusFilterClient-{status}");
        await SeedContractAsync(clientId, status);

        var http = ClientWithToken("Manager");
        var response = await http.GetAsync($"/api/contracts?status={status}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.GetArrayLength().Should().BeGreaterThan(0);
        foreach (var element in doc.RootElement.EnumerateArray())
            element.GetProperty("status").GetString().Should().Be(status.ToString());
    }

    /*  404 edge cases */

    /* 38. DELETE /api/clients/{id} returns 404 when the client does not exist */
    [Fact]
    public async Task DeleteClient_WithNonExistentId_Returns404()
    {
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync("/api/clients/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 39. DELETE /api/contracts/{id} returns 404 when the contract does not exist */
    [Fact]
    public async Task DeleteContract_WithNonExistentId_Returns404()
    {
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync("/api/contracts/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 40. DELETE /api/servicerequests/{id} returns 404 when the service request does not exist */
    [Fact]
    public async Task DeleteServiceRequest_WithNonExistentId_Returns404()
    {
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync("/api/servicerequests/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /*  User management */

    /* 41. DELETE /api/users/{id} as Admin removes the user and returns 204 */
    [Fact]
    public async Task DeleteUser_AsAdmin_Returns204()
    {
        var user = await SeedUserAsync($"firebase-delete-{Guid.NewGuid()}", UserRole.Unassigned);
        var http = ClientWithToken("Admin");

        var response = await http.DeleteAsync($"/api/users/{user.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    /* 42. DELETE /api/users/{id} returns 404 when the user does not exist */
    [Fact]
    public async Task DeleteUser_WithNonExistentId_Returns404()
    {
        var http = ClientWithToken("Admin");

        var response = await http.DeleteAsync("/api/users/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 43. PATCH /api/users/{id}/role assigning Client role without a clientId returns 400 */
    [Fact]
    public async Task AssignClientRole_WithoutClientId_Returns400()
    {
        var user = await SeedUserAsync($"firebase-norole-{Guid.NewGuid()}", UserRole.Unassigned);
        var http = ClientWithToken("Admin");

        // Role = Client but no clientId supplied —> controller rejects before updating
        var response = await http.PatchAsJsonAsync($"/api/users/{user.Id}/role", new { role = "Client" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /* 44. GET /api/users/profile returns 404 when no DB record exists for the JWT subject */
    [Fact]
    public async Task GetUserProfile_WithNoDbProfile_Returns404()
    {
        // Mint a token with a UUID that has no matching User row in the InMemory DB
        var http = ClientWithToken("Manager", firebaseUuid: $"no-profile-{Guid.NewGuid()}");

        var response = await http.GetAsync("/api/users/profile");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 45. POST /api/auth/register with a missing body returns 400 (model validation, no Firebase call) */
    [Fact]
    public async Task PostAuthRegister_WithMissingFields_Returns400()
    {
        var http = factory.CreateClient(); // anonymous —> [AllowAnonymous]
        var payload = new { };             // empty —> [Required] + [EmailAddress] fail on Email

        var response = await http.PostAsJsonAsync("/api/auth/register", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /*  Client-role scoping  */

    /* 46. Client role -> GET /api/servicerequests returns only their own service requests */
    [Fact]
    public async Task GetServiceRequests_AsClientRole_ReturnsOnlyScopedRequests()
    {
        int clientAId = await SeedClientAsync("SRClientA");
        int clientBId = await SeedClientAsync("SRClientB");
        int contractAId = await SeedContractAsync(clientAId, ContractStatus.Active);
        int contractBId = await SeedContractAsync(clientBId, ContractStatus.Active);
        await SeedServiceRequestAsync(contractAId);
        await SeedServiceRequestAsync(contractBId);

        var http = ClientWithToken("Client", clientId: clientAId);
        var response = await http.GetAsync("/api/servicerequests");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        // Every returned SR must belong to a contract under clientAId
        foreach (var element in doc.RootElement.EnumerateArray())
            element.GetProperty("contractId").GetInt32().Should().Be(contractAId,
                "Client role must only see service requests on their own contracts");
    }

    /* 47. DELETE /api/clients/{id} returns 409 when a user account is linked to that client */
    [Fact]
    public async Task DeleteClient_WithLinkedUser_Returns409()
    {
        int clientId = await SeedClientAsync("LinkedClientUser");
        // Seed a Client-role user scoped to this client
        await SeedUserAsync($"firebase-linked-{Guid.NewGuid()}", UserRole.Client, clientId: clientId);
        var http = ClientWithToken("Manager");

        var response = await http.DeleteAsync($"/api/clients/{clientId}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    /* 48. Client role -> GET /api/servicerequests/bycontract/{contractId} on another client's contract returns 403 */
    [Fact]
    public async Task GetServiceRequestsByContract_AsClientRole_WrongContract_Returns403()
    {
        int clientAId = await SeedClientAsync("ByContractA");
        int clientBId = await SeedClientAsync("ByContractB");
        int contractBId = await SeedContractAsync(clientBId, ContractStatus.Active);
        await SeedServiceRequestAsync(contractBId);

        // ClientA tries to read SRs on ClientB's contract
        var http = ClientWithToken("Client", clientId: clientAId);
        var response = await http.GetAsync($"/api/servicerequests/bycontract/{contractBId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /*  File download endpoints  */

    /* 49. GET /api/contracts/{id}/download -> 404 when the contract has no file attached */
    [Fact]
    public async Task DownloadContract_WithNoFileAttached_Returns404()
    {
        int clientId = await SeedClientAsync("NoFileClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync($"/api/contracts/{contractId}/download");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 50. GET /api/contracts/{id}/download -> 403 when a Client role requests another client's file */
    [Fact]
    public async Task DownloadContract_AsClientRole_CrossClientContract_Returns403()
    {
        int clientAId = await SeedClientAsync("DownloadA");
        int clientBId = await SeedClientAsync("DownloadB");

        // Seed a contract for ClientB that has a stored filename so the auth check is reached
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GlmsDbContext>();
        var contract = new Contract
        {
            Name = "FileContract",
            ClientId = clientBId,
            StartDate = DateTime.Today.AddYears(-1),
            EndDate = DateTime.Today.AddYears(1),
            ServiceLevel = ServiceLevel.Standard,
            Status = ContractStatus.Active,
            StoredFileName = "some-uuid.pdf",
            OriginalFileName = "doc.pdf"
        };
        db.Contracts.Add(contract);
        await db.SaveChangesAsync();

        // ClientA tries to download ClientB's contract file
        var http = ClientWithToken("Client", clientId: clientAId);
        var response = await http.GetAsync($"/api/contracts/{contract.Id}/download");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /* 51. GET /api/servicerequests/{id}/download -> 404 when the service request has no file attached */
    [Fact]
    public async Task DownloadServiceRequest_WithNoFileAttached_Returns404()
    {
        int clientId = await SeedClientAsync("NoSRFileClient");
        int contractId = await SeedContractAsync(clientId, ContractStatus.Active);
        int srId = await SeedServiceRequestAsync(contractId);
        var http = ClientWithToken("Manager");

        var response = await http.GetAsync($"/api/servicerequests/{srId}/download");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /* 52. GET /api/servicerequests/{id}/download -> 403 when a Client role requests a file on another client's contract */
    [Fact]
    public async Task DownloadServiceRequest_AsClientRole_CrossClient_Returns403()
    {
        int clientAId = await SeedClientAsync("SRDownloadA");
        int clientBId = await SeedClientAsync("SRDownloadB");

        // Seed a service request under ClientB that has a stored filename so the auth check is reached
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GlmsDbContext>();
        var contract = new Contract
        {
            Name = "SRFileContract",
            ClientId = clientBId,
            StartDate = DateTime.Today.AddYears(-1),
            EndDate = DateTime.Today.AddYears(1),
            ServiceLevel = ServiceLevel.Standard,
            Status = ContractStatus.Active
        };
        db.Contracts.Add(contract);
        await db.SaveChangesAsync();

        var sr = new ServiceRequest
        {
            ContractId = contract.Id,
            Description = "Has a file",
            CostOriginal = 100m,
            CostZar = 1850m,
            OriginalCurrency = "USD",
            StoredFileName = "some-uuid.pdf",
            OriginalFileName = "evidence.pdf"
        };
        db.ServiceRequests.Add(sr);
        await db.SaveChangesAsync();

        // ClientA tries to download a file on ClientB's service request
        var http = ClientWithToken("Client", clientId: clientAId);
        var response = await http.GetAsync($"/api/servicerequests/{sr.Id}/download");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
