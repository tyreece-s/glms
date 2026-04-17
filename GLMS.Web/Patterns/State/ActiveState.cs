using GLMS.Web.Models.Enums;

namespace GLMS.Web.Patterns.State;

// Represents a contract that is live and in effect.
// -> Only state that permits service request creation.

public class ActiveState : IContractState
{
    public bool CanCreateServiceRequest() => true;

    public string GetStatusName() => ContractStatus.Active.ToString();
}