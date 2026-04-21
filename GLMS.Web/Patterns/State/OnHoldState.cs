namespace GLMS.Web.Patterns.State;

/* 
On Hold State:
-> represents a contract that has been temporarily suspended.
-> service requests are blocked until the hold is lifted.
-> returns false.
*/

public class OnHoldState : IContractState
{
    public bool CanCreateServiceRequest() => false;
    public string GetStatusName() => "On Hold"; // this enum needs a space, so hardcoded string
}