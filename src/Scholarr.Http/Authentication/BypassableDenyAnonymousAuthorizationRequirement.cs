using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace Scholarr.Http.Authentication
{
    public class BypassableDenyAnonymousAuthorizationRequirement : DenyAnonymousAuthorizationRequirement
    {
    }
}
