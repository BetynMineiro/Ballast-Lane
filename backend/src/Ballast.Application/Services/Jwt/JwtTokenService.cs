using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Jwt.Models;
using Ballast.CrossCutting.Configurations;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.Services.Jwt;

/// <summary>Generates JWT access and refresh tokens (HS256). Claims: sub, email, jti, name, roles.</summary>
public class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;

    public TokenResult GenerateToken(ApplicationUser user, IEnumerable<string>? roles = null, bool rememberMe = true)
    {
        var creds = JwtSigningKeyBuilder.CreateSigningCredentials(_options);
        var accessExpiresAt = DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes);
        var refreshDays = rememberMe ? _options.RefreshTokenExpirationDays : _options.RefreshTokenExpirationSessionDays;
        var refreshExpiresAt = DateTime.UtcNow.AddDays(refreshDays);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (roles != null)
            claims.AddRange(roles.Where(static r => !string.IsNullOrWhiteSpace(r)).Select(r => new Claim("roles", r.Trim())));

        var displayName = user.UserName;
        if (string.IsNullOrWhiteSpace(displayName))
            displayName = user.Email;
        if (!string.IsNullOrWhiteSpace(displayName))
            claims.Add(new Claim(JwtRegisteredClaimNames.Name, displayName.Trim()));

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: accessExpiresAt,
            signingCredentials: creds);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return new TokenResult
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiresAtUtc = accessExpiresAt,
            RefreshTokenExpiresAtUtc = refreshExpiresAt
        };
    }
}
