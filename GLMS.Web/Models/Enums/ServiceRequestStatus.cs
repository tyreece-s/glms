namespace GLMS.Web.Models.Enums;

/*
Service Request Status Enum:
-> Represents the current processing state of a service requests 
*/
public enum ServiceRequestStatus
{
    Pending,      // Raised but not yet assigned
    InProgress,   // Actively being fulfilled
    Completed,    // Job done -> ready for billing
    Cancelled     // Withdrawn or unfulfillable —> kept for auditing/history
}