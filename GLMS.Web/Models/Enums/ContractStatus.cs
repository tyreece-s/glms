namespace GLMS.Web.Models.Enums;

/* 
Contract Status Enum:
—> 4 possible states a contract can be in.
-> Single source of truth for contract status 
-> DB stores it, State pattern reads it, CoR chain checks it, UI displays it (Softinbit, 2023) (Refactoring Guru, n.d.)
*/

public enum ContractStatus
{
    Draft,
    Active,
    Expired,
    OnHold
}