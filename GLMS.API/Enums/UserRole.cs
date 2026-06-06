namespace GLMS.API.Enums;

/*
UserRole Enum:
-> Defines the access levels available in the GLMS role-based authorisation system
-> Stored as string in the DB via .HasConversion<string>() in GlmsDbContext
-> New registrations default to Unassigned -> Admin promotes to a functional role
*/
public enum UserRole
{
    Admin,       // Full CRUD + user management
    Manager,     // Full CRUD on all data, read-only users
    Sales,       // Full CRUD on service requests, read-only clients and contracts
    Client,      // Read-only, scoped to own contracts and service requests via ClientId FK
    Unassigned   // Newly registered — access blocked until Admin assigns a role
}
