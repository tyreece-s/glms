using GLMS.Web.Models.Enums;

namespace GLMS.Web.Patterns.State;

/* 
Draft State:
-> represents a contract that has been created but not yet finalised.
-> service requests are not permitted as the agreement is not in effect. 
-> returns false.
*/

public class DraftState : IContractState
{
    public bool CanCreateServiceRequest() => false;
    public string GetStatusName() => ContractStatus.Draft.ToString(); // convert enum name to string (Reddy, 2025)
}