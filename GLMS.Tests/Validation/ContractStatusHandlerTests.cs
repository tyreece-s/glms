using FluentAssertions;
using GLMS.API.DTOs;
using GLMS.API.Models;
using GLMS.API.Patterns.State;
using GLMS.API.Patterns.Validation;

namespace GLMS.Tests.Validation;

/*
ContractStatusHandlerTests
-> Tests the First Handler in the CoR Chain in isolation, outside the chain (Refactoring Guru, n.d.)
-> The handler delegates its decision to the contracts current IContractState,
   so these tests confirm three things: 
   - check against nulls, 
   - that Active flows through to the next handler
   - that every non-Active status is rejected (Djokic, 2024)
 */

public class ContractStatusHandlerTests
{
    // Helper which builds a minimal ValidationContext carrying the supplied contract.
    private static ValidationContext MakeContext(Contract? contract) => new()
    {
        Request = new ServiceRequestDto { CostAmount = 100, Currency = "USD" },
        Contract = contract
    };

    // 1. A null contract is rejected with a clear error.
    [Fact]
    public void Handle_NullContract_ReturnsInvalid()
    {
        // Arrange: build the handler and a context with no contract.
        var handler = new ContractStatusHandler();
        var context = MakeContext(null);

        // Act: run the handler on its own
        var result = handler.Handle(context);

        // Assert: result is invalid and the message mentions the missing contract.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("not found");
    }

    // 2. A contract whose State field has not been loaded is rejected with a clear error.
    [Fact]
    public void Handle_NullState_ReturnsInvalid()
    {
        // Contract exists but its State was never set
        var contract = new Contract { State = null };
        var handler = new ContractStatusHandler();

        var result = handler.Handle(MakeContext(contract));

        // Rejected with a message that points at the missing state so the bug is easy to trace.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("state");
    }

    // 3. An Active contract passes through to the next handler.
    [Fact]
    public void Handle_ActiveContract_PassesThrough()
    {
        // An Active contract should not be blocked by this handler.
        var contract = new Contract { State = new ActiveState() };
        var handler = new ContractStatusHandler();

        // No next handler has been wired up, so the base class returns success on pass-through.
        var result = handler.Handle(MakeContext(contract));

        result.IsValid.Should().BeTrue();
    }

    // 4. Every non-Active status (Expired, On Hold, Draft) is rejected, and the status name is included in the error message.
    [Theory]
    [InlineData(typeof(ExpiredState), "Expired")]
    [InlineData(typeof(OnHoldState), "On Hold")]
    [InlineData(typeof(DraftState), "Draft")]
    public void Handle_NonActiveContract_ReturnsInvalidWithStatusName(Type stateType, string expectedSubstring)
    {
        // Build the concrete blocking state for this row.
        var state = (IContractState)Activator.CreateInstance(stateType)!;
        var contract = new Contract { State = state };
        var handler = new ContractStatusHandler();

        var result = handler.Handle(MakeContext(contract));

        // Rejected and the error message names the blocking status so the user sees why.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain(expectedSubstring);
    }
}