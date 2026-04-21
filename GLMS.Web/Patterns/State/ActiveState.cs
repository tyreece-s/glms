using GLMS.Web.Models.Enums;

namespace GLMS.Web.Patterns.State;

/* 
Active State: 
-> represents a contract that is currently active.
-> service requests are permitted as the agreement is in effect. 
-> returns true.
*/

public class ActiveState : IContractState
{
    public bool CanCreateServiceRequest() => true;
    public string GetStatusName() => ContractStatus.Active.ToString(); // convert enum name to string (Reddy, 2025)
}