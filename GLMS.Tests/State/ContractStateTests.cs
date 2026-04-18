using FluentAssertions;
using GLMS.Web.Models.Enums;
using GLMS.Web.Patterns.State;

namespace GLMS.Tests.State;

// Unit tests with xUnit for all 4 concrete states and ContractStateFactory.
// Each test is isolated —> no DB, no HTTP, no DI container.
// Uses FluentAssertions for readable assertions e.g. .Should().BeTrue() instead of xUnits built-in Assert class.
// -> easier to naturally specify the expected outcome of a TDD style unit test.
// (Fluent Assertions, 2026) (Smith, 2024) (ardalis, 2025) (Tripathi, 2024)

public class ContractStateTests
{
    // 1. CanCreateServiceRequest behaviour per state
    // -> Tests to see if service request creation is correctly allowed or disallowed based on the contract state.

    [Fact] // attribute declares a test method thats run by the test runner.
    public void ActiveState_CanCreateServiceRequest_ReturnsTrue()
    {
        // An Active contract must allow service requests —> core business rule.
        new ActiveState().CanCreateServiceRequest().Should().BeTrue(); // FluentAssertions syntax -> calls the method and asserts it returns true.
    }

    [Fact]
    public void DraftState_CanCreateServiceRequest_ReturnsFalse()
    {
        // Agreement not yet finalised —> no requests allowed.
        new DraftState().CanCreateServiceRequest().Should().BeFalse();
    }

    [Fact]
    public void ExpiredState_CanCreateServiceRequest_ReturnsFalse()
    {
        // Legal agreement expired —> no requests allowed.
        new ExpiredState().CanCreateServiceRequest().Should().BeFalse();
    }

    [Fact]
    public void OnHoldState_CanCreateServiceRequest_ReturnsFalse()
    {
        // Contract suspended —> no requests allowed.
        new OnHoldState().CanCreateServiceRequest().Should().BeFalse();
    }

    // 2. GetStatusName returns correct strings
    // -> These strings shown to the user, so the exact values matter (e.g. error messages etc)

    [Fact]
    public void ActiveState_GetStatusName_ReturnsActive()
    {
        new ActiveState().GetStatusName().Should().Be("Active");
    }

    [Fact]
    public void DraftState_GetStatusName_ReturnsDraft()
    {
        new DraftState().GetStatusName().Should().Be("Draft");
    }

    [Fact]
    public void ExpiredState_GetStatusName_ReturnsExpired()
    {
        new ExpiredState().GetStatusName().Should().Be("Expired");
    }

    [Fact]
    public void OnHoldState_GetStatusName_ReturnsOnHold()
    {
        new OnHoldState().GetStatusName().Should().Be("On Hold");
    }

    // 3. ContractStateFactory 
    // —> correct type per enum value, and throws exception for invalid enum values.

    [Fact]
    public void Factory_Draft_ReturnsDraftState()
    {
        ContractStateFactory.Create(ContractStatus.Draft).Should().BeOfType<DraftState>();
    }

    [Fact]
    public void Factory_Active_ReturnsActiveState()
    {
        ContractStateFactory.Create(ContractStatus.Active).Should().BeOfType<ActiveState>();
    }

    [Fact]
    public void Factory_Expired_ReturnsExpiredState()
    {
        ContractStateFactory.Create(ContractStatus.Expired).Should().BeOfType<ExpiredState>();
    }

    [Fact]
    public void Factory_OnHold_ReturnsOnHoldState()
    {
        ContractStateFactory.Create(ContractStatus.OnHold).Should().BeOfType<OnHoldState>();
    }

    [Fact]
    public void Factory_InvalidEnum_ThrowsArgumentOutOfRangeException()
    {
        // Ensures the factory never silently returns null if a new ContractStatus value is added but the factory is not updated.

        var invalidStatus = (ContractStatus)99;

        // Action is a delegate —> stores the method call as an object without executing it yet. 
        // FluentAssertions then calls act itself -> wraps it in a try/catch internally -> checks that the right exception was thrown.
        // (Fluent Assertions, 2026)
        Action act = () => ContractStateFactory.Create(invalidStatus);  // cast invalid int, simulates unkown enum value from DB.
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}

// References:
// - ardalis (2025). Unit testing C# code in .NET using dotnet test and xUnit - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-csharp-with-xunit [Accessed 17 Apr. 2026].
// - Smith, C. (2024). Fluent Assertions in C# Unit Tests. [online] Medium. Available at: https://csmithblog.medium.com/fluent-assertions-in-c-unit-tests-e6a08b2d9fe7 [Accessed 17 Apr. 2026].
// - Fluent Assertions. (2026). Exceptions. [online] Available at: https://fluentassertions.com/exceptions/ [Accessed 17 Apr. 2026].
// - Tripathi, P. (2024). Test Driven Development: Principles, Practices, and Pragmatic Implementation. [online] Medium. Available at: https://medium.com/@tripathi.pratul/test-driven-development-a27cbea53360 [Accessed 17 Apr. 2026].