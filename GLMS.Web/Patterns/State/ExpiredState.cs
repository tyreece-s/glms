using GLMS.Web.Models.Enums;

namespace GLMS.Web.Patterns.State;

// Represents a contract which its end date has passed.
// -> No new service requests may be raised as the legal agreement is no longer valid.

public class ExpiredState : IContractState
{
    public bool CanCreateServiceRequest() => false;

    public string GetStatusName() => ContractStatus.Expired.ToString();
}