using FluentAssertions;
using GLMS.Web.Models.Enums;
using GLMS.Web.Patterns.State;

namespace GLMS.Tests.State;

/*
 ContractStateTests
-> Tests the state pattern implementation for Contract, which restores runtime behaviour lost 
   when the entity is saved to the database (Khan, 2023)
 -> Tests the four IContractState implementations (ActiveState, DraftState,
   ExpiredState, OnHoldState) and the ContractStateFactory that maps a
   ContractStatus enum value to the correct concrete state (Emre Berk Göğer, 2025)
-> Each concern is covered by one [Theory] driven across all four states and one factory
   check that protects against future enum values that have no corresponding state class (Round The Code, 2025)
 */

public class ContractStateTests
{
    // 1. Only Active allows a ServiceRequest to be created - Draft, Expired, and On Hold all block it.
    [Theory]
    [InlineData(typeof(ActiveState), true)]
    [InlineData(typeof(DraftState), false)]
    [InlineData(typeof(ExpiredState), false)]
    [InlineData(typeof(OnHoldState), false)]
    public void CanCreateServiceRequest_ReturnsExpectedResultPerState(Type stateType, bool expected)
    {
        // Arrange: build an instance of the state type supplied by the current InlineData row.
        var state = (IContractState)Activator.CreateInstance(stateType)!;

        // Act: ask the state whether a service request is allowed.
        var actual = state.CanCreateServiceRequest();

        // Assert: the answer matches the expected value for that state.
        actual.Should().Be(expected);
    }

    // 2. Each state returns its correct display name
    [Theory]
    [InlineData(typeof(ActiveState), "Active")]
    [InlineData(typeof(DraftState), "Draft")]
    [InlineData(typeof(ExpiredState), "Expired")]
    [InlineData(typeof(OnHoldState), "On Hold")]
    public void GetStatusName_ReturnsExpectedDisplayNamePerState(Type stateType, string expected)
    {
        // Build the concrete state for this row.
        var state = (IContractState)Activator.CreateInstance(stateType)!;

        // Each state owns its own display name
        state.GetStatusName().Should().Be(expected);
    }

    // 3. The factory returns the matching concrete state for each valid ContractStatus value.
    [Theory]
    [InlineData(ContractStatus.Active, typeof(ActiveState))]
    [InlineData(ContractStatus.Draft, typeof(DraftState))]
    [InlineData(ContractStatus.Expired, typeof(ExpiredState))]
    [InlineData(ContractStatus.OnHold, typeof(OnHoldState))]
    public void Factory_Create_ReturnsCorrectStatePerEnumValue(ContractStatus status, Type expectedStateType)
    {
        // Factory maps each enum value to the correct concrete state class.
        ContractStateFactory.Create(status).Should().BeOfType(expectedStateType);
    }

    // 4. Passing an invalid ContractStatus value to the factory throws instead of returning null.
    [Fact]
    public void Factory_InvalidEnum_ThrowsArgumentOutOfRangeException()
    {
        // An enum value that doesnt map to any state class.
        var invalidStatus = (ContractStatus)99;

        // Calling the factory should return an error and not null
        Action act = () => ContractStateFactory.Create(invalidStatus);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}