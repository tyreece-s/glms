using GLMS.API.Enums;

namespace GLMS.API.Patterns.State;

/* 
Expired State:
-> represents a contract which its end date has passed.
-> no new service requests may be raised as the legal agreement is no longer valid.
-> returns false.
*/

public class ExpiredState : IContractState
{
    public bool CanCreateServiceRequest() => false;
    public string GetStatusName() => ContractStatus.Expired.ToString();
}