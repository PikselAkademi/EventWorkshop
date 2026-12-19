using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EventWorkshop.API.DTOs.Auth;
using EventWorkshop.API.Models.Entities;
using Microsoft.IdentityModel.Tokens;

namespace EventWorkshop.API.Services;

/// <summary>Giriş yapmasına izin verilen hesaplar için süreli JWT üretir.</summary>
/// <param name="issuer">Tokenı düzenleyen uygulamayı tanımlayan değer.</param>
/// <param name="audience">Tokenın kullanılacağı API'yi tanımlayan değer.</param>
/// <param name="key">Tokenı imzalamak için kullanılan simetrik anahtar.</param>
/// <param name="minutes">Tokenın dakika cinsinden geçerlilik süresi.</param>
public sealed class TokenService(string issuer, string audience, SymmetricSecurityKey key, int minutes)
{
    /// <summary>Hesabın kimliğini ve rolünü taşıyan tokenı imzalar, bitiş zamanı ile birlikte döndürür.</summary>
    /// <param name="account">Giriş bilgileri ve aktifliği doğrulanmış hesap.</param>
    public TokenResult Issue(Account account)
    {
        var expiry = DateTimeOffset.UtcNow.AddMinutes(minutes);
        var jwt = new JwtSecurityToken(
            issuer,
            audience,
            // sub hesap kimliğini, role erişim rolünü, jti ise bu tokenın benzersiz kimliğini taşır.
            [
                new Claim("sub", account.Id.ToString()),
                new Claim("name", account.FullName),
                new Claim("role", account.Role),
                new Claim("jti", Guid.NewGuid().ToString())
            ],
            expires: expiry.UtcDateTime,
            signingCredentials: new(key, SecurityAlgorithms.HmacSha256));

        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);
        return new TokenResult(accessToken, expiry);
    }
}
