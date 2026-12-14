using System.Security.Claims;
using System.Text;
using Fashire.Modules.Identity.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Fashire.Modules.Identity.Services;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public string Secret { get; set; } = "";
    public string Issuer { get; set; } = "fashire-api";
    public string Audience { get; set; } = "fashire-clients";
    public int ExpiresHours { get; set; } = 72;

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Secret));
}

public sealed class JwtTokenService(IOptions<JwtOptions> options)
{
    public (string token, DateTime expiresAt) Issue(User user)
    {
        var o = options.Value;
        var expires = DateTime.UtcNow.AddHours(o.ExpiresHours);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = o.Issuer,
            Audience = o.Audience,
            Expires = expires,
            SigningCredentials = new SigningCredentials(o.SigningKey, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.MobilePhone, user.PhoneNumber),
            ]),
        });
        return (token, expires);
    }
}
