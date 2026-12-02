namespace KMS.Application.Identity;

public static class AccountAccess
{
    public const string SuperAdmin = "SuperAdmin";
    public const string ProfileRead = "profile.read";
    public const string PermissionClaim = "permission";

    public static bool CanSignIn(bool active, bool locked) => active && !locked;
}
