namespace KMS.Api.Auth;

internal static class SessionCookie
{
    internal const string Name = "__Host-KmsRefresh";
    internal static CookieOptions Options(DateTimeOffset? expires = null) => new()
    {
        Secure = true, HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/", Expires = expires
    };

    // Cross-origin scripts cannot send this header without an allowed CORS preflight.
    internal static bool HasCsrfHeader(HttpRequest request) =>
        request.Headers["X-KMS-CSRF"] is { Count: 1 } values && values[0] == "1";
}
