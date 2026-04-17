namespace GLMS.Web.Patterns.State;

// Represents a contract that has been temporarily suspended.
// -> Service requests are blocked until the hold is lifted.

public class OnHoldState : IContractState
{
    public bool CanCreateServiceRequest() => false;

    public string GetStatusName() => "On Hold"; // this enum needs a space, so hardcoded string
}