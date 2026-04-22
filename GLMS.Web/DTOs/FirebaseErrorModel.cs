namespace GLMS.Web.DTOs;

// This dto is used to deserialise Firebase error payload
public class FirebaseErrorModel
{
    public FirebaseError? error { get; set; }
}

public class FirebaseError
{
    public int code { get; set; }
    public string message { get; set; } = string.Empty;
}
