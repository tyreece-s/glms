using FluentAssertions;
using GLMS.Web.DTOs;
using GLMS.Web.Models;
using GLMS.Web.Patterns.Validation;

namespace GLMS.Tests.Validation;

// Unit tests for CostValidationHandler.
// -> Covers: positive cost passes, zero blocked, negative blocked
// -> Zero and negative cases
public class CostValidationHandlerTests
{
    // Builds a minimal ValidationContext with the given cost amount
    private static ValidationContext MakeContext(decimal cost) => new()
    {
        Request = new ServiceRequestDto
        {
            CostAmount = cost,
            Currency = "USD"
        },
        Contract = new Contract { State = new Web.Patterns.State.ActiveState() }
    };

    // 1. Positive cost -> passes through, base returns success
    [Fact]
    public void Handle_PositiveCost_PassesThrough()
    {
        var handler = new CostValidationHandler();

        var result = handler.Handle(MakeContext(100));

        result.IsValid.Should().BeTrue();
    }

    // 2. Zero cost -> blocked
    [Fact]
    public void Handle_ZeroCost_ReturnsInvalid()
    {
        var handler = new CostValidationHandler();

        var result = handler.Handle(MakeContext(0));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("greater than zero");
    }

    // 3. Negative cost -> blocked
    [Fact]
    public void Handle_NegativeCost_ReturnsInvalid()
    {
        var handler = new CostValidationHandler();

        var result = handler.Handle(MakeContext(-50));

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("greater than zero");
    }
}