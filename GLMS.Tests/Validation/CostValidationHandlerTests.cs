using FluentAssertions;
using GLMS.API.DTOs;
using GLMS.API.Models;
using GLMS.API.Patterns.State;
using GLMS.API.Patterns.Validation;

namespace GLMS.Tests.Validation;

/*
CostValidationHandlerTests
-> Tests the third handler in the CoR chain in isolation (Djokic, 2024)
-> Checks the cost on a service request must be greater than zero.
 */

public class CostValidationHandlerTests
{
    // Helper which builds a minimal ValidationContext carrying the supplied cost amount.
    private static ValidationContext MakeContext(decimal cost) => new()
    {
        Request = new ServiceRequestDto
        {
            CostAmount = cost,
            Currency = "USD"
        },
        Contract = new Contract { State = new ActiveState() }
    };

    // 1. A positive cost passes through to the next handler.
    [Fact]
    public void Handle_PositiveCost_PassesThrough()
    {
        // Arrange: build the handler under test.
        var handler = new CostValidationHandler();

        // Act: run the handler against a context with a positive cost.
        var result = handler.Handle(MakeContext(100));

        // Assert: no next handler is wired so a valid cost returns success from the base class.
        result.IsValid.Should().BeTrue();
    }

    // 2. Zero and negative costs are both rejected with the same error.
    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Handle_NonPositiveCost_ReturnsInvalid(decimal cost)
    {
        // Build the handler and run it against the bad cost from this row.
        var handler = new CostValidationHandler();

        var result = handler.Handle(MakeContext(cost));

        // Both zero and negative fail the same rule, with the same error message.
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("greater than zero");
    }
}