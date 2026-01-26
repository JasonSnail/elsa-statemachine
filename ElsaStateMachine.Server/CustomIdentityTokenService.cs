using Elsa.Identity.Contracts;
using Elsa.Identity.Entities;
using Elsa.Identity.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace ElsaStateMachine.Server;

/// <summary>
/// 自訂 Identity Token Service，確保 JWT 包含 Role 的 Permission claims
/// </summary>
public class CustomIdentityTokenService : IIdentityTokenService
{
    private readonly IRoleStore _roleStore;
    private readonly IdentityTokenOptions _options;

    public CustomIdentityTokenService(IRoleStore roleStore, IdentityTokenOptions options)
    {
        _roleStore = roleStore;
        _options = options;
    }

    public async Task<AccessToken> GenerateAccessTokenAsync(User user, CancellationToken cancellationToken = default)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Name, user.Name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // 加入 Role claims
        if (user.Roles != null)
        {
            foreach (var roleName in user.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, roleName));

                // 查找 Role 並加入其 Permissions
                var roles = await _roleStore.FindManyAsync(new RoleFilter(), cancellationToken);
                var role = roles.FirstOrDefault(r => r.Name == roleName);
                
                if (role?.Permissions != null)
                {
                    foreach (var permission in role.Permissions)
                    {
                        claims.Add(new Claim("permissions", permission));
                    }
                }
            }
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var expires = now.Add(_options.AccessTokenLifetime);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer ?? "http://elsa.api",
            audience: _options.Audience ?? "http://elsa.api",
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: credentials
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return new AccessToken
        {
            Token = tokenString,
            ExpiresIn = (int)_options.AccessTokenLifetime.TotalSeconds
        };
    }

    public async Task<AccessToken> GenerateRefreshTokenAsync(User user, CancellationToken cancellationToken = default)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Name, user.Name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var expires = now.Add(_options.RefreshTokenLifetime);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer ?? "http://elsa.api",
            audience: _options.Audience ?? "http://elsa.api",
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: credentials
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return new AccessToken
        {
            Token = tokenString,
            ExpiresIn = (int)_options.RefreshTokenLifetime.TotalSeconds
        };
    }
}
