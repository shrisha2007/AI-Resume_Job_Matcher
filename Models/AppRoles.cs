namespace ResumeJobMatcher.Models;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Candidate = "Candidate";
}

public static class AuthSchemes
{
    // Bearer first so unauthenticated API calls get 401 (not a login redirect).
    public const string Api = "Bearer,Identity.Application";
}
