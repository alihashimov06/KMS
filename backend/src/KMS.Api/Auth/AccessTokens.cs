using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using KMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace KMS.Api.Auth;

public sealed class AccessTokens(IConfiguration config, SymmetricSecurityKey key,
    IUserClaimsPrincipalFactory<ApplicationUser> principals)
{
    public async Task<TokenResponse> IssueAsync(ApplicationUser user, Guid sessionId)
    {
        var principal = await principals.CreateAsync(user);
        var claims = principal.Claims.Where(c => c.Type != "AspNet.Identity.SecurityStamp").ToList();
        claims.Add(new Claim("sid", sessionId.ToString()));
        claims.Add(new Claim("session_version", SessionVersion(user)));
        var expires = DateTime.UtcNow.AddMinutes(5);
        var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims,
            expires: expires, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public static string SessionVersion(ApplicationUser user) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(user.SecurityStamp!)));
}

public sealed record TokenResponse(string AccessToken, DateTime ExpiresAtUtc);
