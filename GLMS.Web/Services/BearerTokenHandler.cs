using System.Net.Http.Headers;

namespace GLMS.Web.Services;

/*
BearerTokenHandler:
-> DelegatingHandler that reads the JWT from the glms_auth HttpOnly cookie
-> Attaches it as an Authorization: Bearer header on every outgoing API request (Microsoft, 2024)
*/
public class BearerTokenHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = accessor.HttpContext?.Request.Cookies["glms_auth"];
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, ct);
    }
}
