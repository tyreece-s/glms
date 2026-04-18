using FluentAssertions;
using GLMS.Web.DTOs;
using GLMS.Web.Models;
using GLMS.Web.Patterns.State;
using GLMS.Web.Patterns.Validation;

namespace GLMS.Tests.Validation;

// Unit tests for ContractStatusHandler.
// -> Tests every branch: null contract, null state, each concrete state
// -> Proves cross-pattern wiring: handler correctly delegates to IContractState
// -> No mocks needed — concrete state objects are cheap to instantiate
public class ContractStatusHandlerTests
{
    // Builds a minimal ValidationContext with the given contract
    private static ValidationContext MakeContext(Contract? contract) => new()
    {
        Request = new ServiceRequestDto { CostAmount = 100, Currency = "USD" },
        Contract = contract
    };

    // 1. Null contract -> invalid
    [Fact]
    public void Handle_NullContract_ReturnsInvalid()
    {
        var handler = new ContractStatusHandler();
        var result = handler.Handle(MakeContext(null));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("not found");
    }

    // 2. Contract with null State -> invalid (service layer failed to resolve state)
    [Fact]
    public void Handle_NullState_ReturnsInvalid()
    {
        var contract = new Contract { State = null };
        var handler = new ContractStatusHandler();

        var result = handler.Handle(MakeContext(contract));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("state");
    }

    // 3. Active contract -> passes through (CanCreateServiceRequest returns true)
    [Fact]
    public void Handle_ActiveContract_PassesThrough()
    {
        var contract = new Contract { State = new ActiveState() };
        var handler = new ContractStatusHandler();

        var result = handler.Handle(MakeContext(contract));

        // No next handler wired -> base returns success
        result.IsValid.Should().BeTrue();
    }

    // 4. Expired contract -> invalid with descriptive message
    [Fact]
    public void Handle_ExpiredContract_ReturnsInvalid()
    {
        var contract = new Contract { State = new ExpiredState() };
        var handler = new ContractStatusHandler();

        var result = handler.Handle(MakeContext(contract));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Expired");
    }

    // 5. OnHold contract -> invalid
    [Fact]
    public void Handle_OnHoldContract_ReturnsInvalid()
    {
        var contract = new Contract { State = new OnHoldState() };
        var handler = new ContractStatusHandler();

        var result = handler.Handle(MakeContext(contract));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("On Hold");
    }

    // 6. Draft contract -> invalid
    [Fact]
    public void Handle_DraftContract_ReturnsInvalid()
    {
        var contract = new Contract { State = new DraftState() };
        var handler = new ContractStatusHandler();

        var result = handler.Handle(MakeContext(contract));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Draft");
    }
}