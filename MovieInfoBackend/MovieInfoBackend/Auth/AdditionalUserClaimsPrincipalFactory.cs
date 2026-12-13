using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MovieInfoBackend.Helpers;

namespace MovieInfoBackend.Auth;

public class AdditionalUserClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> optionsAccessor)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, optionsAccessor)
{
    public override async Task<ClaimsPrincipal> CreateAsync(ApplicationUser user)
    {
        ClaimsPrincipal principal = await base.CreateAsync(user);

        ClaimsIdentity? identity = principal.Identity as ClaimsIdentity ?? throw new InvalidOperationException("ClaimsIdentity was null");
        List<Claim> claims = [];

        // NOTE: Because claims are stored in a cookie, they are only ever updated at login
        // This can be changed later if needed, by doing RefreshSignInAsync() followed by GetClaimsAsync()
        // Or by only storing a session ID and always looking up user claims at runtime
        if (!String.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(ClaimTypes.Role, ProgramConstants.LoggedInUsersOnlyPolicyClaimName));
        }
        if (user.IsSearchUser)
        {
            claims.Add(new Claim(ClaimTypes.Role, ProgramConstants.SearchUsersOnlyPolicyClaimName));
        }

        identity.AddClaims(claims);
        return principal;
    }
}